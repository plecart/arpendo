"""La forme d'erreur de l'api (ADR ``backend-09``, décision 4) : ``{"detail": {"code": "…"}}``,
que refuse une route, un middleware, ou FastAPI avant la route.

Une route inconnue (404) ou une méthode qu'elle ne sert pas (405) gardent la forme de Starlette,
``{"detail": "Not Found"}`` — mesuré le 15 décembre 2026, Starlette 1.6.0."""

from collections.abc import Mapping

from fastapi import Request, status
from fastapi.exceptions import RequestValidationError
from starlette.responses import JSONResponse


def error_response(
    status_code: int, code: str, headers: Mapping[str, str] | None = None
) -> JSONResponse:
    """Une réponse d'erreur hors d'une route — middleware ou gestionnaire d'exception. Une route,
    elle, lève ``HTTPException(status, {"code": …})``, que FastAPI rend sous la même forme."""
    return JSONResponse({"detail": {"code": code}}, status_code=status_code, headers=headers)


async def invalid_request(_: Request, __: RequestValidationError) -> JSONResponse:
    """Le gestionnaire du 422 natif de FastAPI — corps ou paramètre malformé : ``requete_invalide``.

    Le détail de la validation n'est pas rendu : FastAPI y recopie l'entrée refusée
    (``fastapi/exception_handlers.py``, ``exc.errors()``), un jeton compris. Les 422 propres à une
    route — ``pseudo_format``, ``pseudo_refuse`` — sont des ``HTTPException`` : ils ne passent pas
    par ici.
    """
    return error_response(status.HTTP_422_UNPROCESSABLE_CONTENT, "requete_invalide")
