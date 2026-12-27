"""La borne des corps de requête : 4 Kio au plus sur les routes du compte, 64 Kio sur celle des lots
de positions (ADR ``backend-09``, décision 4) ; 4 Kio aussi sur celles de la partie."""

from fastapi import status
from starlette.datastructures import Headers
from starlette.responses import JSONResponse
from starlette.types import ASGIApp, Message, Receive, Scope, Send

from arpendo_api.core.errors import error_response

MAX_BODY_BYTES_BY_ROOT = {
    "/v1/auth": 4_096,
    "/v1/compte": 4_096,
    "/v1/partie": 4_096,
    "/v1/invitation": 4_096,
    "/v1/positions": 65_536,
}
"""Les racines dont le corps est borné, elles et ce qui est dessous, et la taille en octets au-delà
de laquelle la requête est refusée en 413. ``/v1/compteur`` n'est pas sous ``/v1/compte``."""


def _too_large() -> JSONResponse:
    return error_response(status.HTTP_413_CONTENT_TOO_LARGE, "corps_trop_volumineux")


def _max_bytes(path: str) -> int | None:
    """La borne de la racine bornée que ce chemin est, ou sous laquelle il est ; sinon ``None``."""
    for root, max_bytes in MAX_BODY_BYTES_BY_ROOT.items():
        if path == root or path.startswith(f"{root}/"):
            return max_bytes
    return None


def _declared_too_large(scope: Scope, max_bytes: int) -> bool:
    """Dit si le ``Content-Length`` annonce déjà plus que la borne.

    ``isdecimal`` avant ``int`` : derrière uvicorn, h11 n'a laissé passer qu'un entier, mais un
    appel ASGI direct peut porter n'importe quoi, et un en-tête illisible ne doit pas faire une
    500. Il est alors ignoré, et c'est le décompte des octets qui tranche.

    Ses zéros de tête retirés — h11 les laisse passer —, un nombre plus long que la borne la
    dépasse : il n'est jamais converti, comme dans ``_below`` (``core/version.py``). ``int()``
    refuse au-delà de 4 300 chiffres, et ferait d'un refus une 500.
    """
    declared = Headers(scope=scope).get("content-length", "")
    digits = declared.lstrip("0") or "0"
    return declared.isdecimal() and (len(digits) > len(str(max_bytes)) or int(digits) > max_bytes)


class BodyLimitMiddleware:
    """Refuse en **413** un corps qui passe la borne de sa racine (``MAX_BODY_BYTES_BY_ROOT``).

    Middleware ASGI **pur**, comme le limiteur, et parce qu'il le faut : une dépendance FastAPI
    n'arrive qu'après la lecture du corps, et un corps ``chunked`` n'a pas de ``Content-Length``
    à lire d'avance. Un ``Content-Length`` trop grand est refusé sans rien lire ; sinon le corps est
    lu jusqu'à la borne, puis **rejoué** à l'application en un seul message — les lectures
    suivantes vont au serveur, qui y annoncera une déconnexion.

    Le plus intérieur des middlewares (``create_app``) : une 426 et un 429 passent avant lui, et
    un corps trop gros est compté par le limiteur comme une autre requête.
    """

    def __init__(self, app: ASGIApp) -> None:
        self.app = app

    async def __call__(self, scope: Scope, receive: Receive, send: Send) -> None:
        """Borne les requêtes HTTP des chemins bornés ; laisse passer tout le reste."""
        max_bytes = _max_bytes(scope["path"]) if scope["type"] == "http" else None
        if max_bytes is None:
            return await self.app(scope, receive, send)
        if _declared_too_large(scope, max_bytes):
            return await _too_large()(scope, receive, send)

        body = b""
        more_body = True
        while more_body:
            message = await receive()
            if message["type"] == "http.disconnect":
                return
            body += message.get("body", b"")
            if len(body) > max_bytes:
                return await _too_large()(scope, receive, send)
            more_body = message.get("more_body", False)

        replay: Message | None = {"type": "http.request", "body": body, "more_body": False}

        async def replayed() -> Message:
            nonlocal replay
            if replay is None:
                return await receive()
            message, replay = replay, None
            return message

        await self.app(scope, replayed, send)
