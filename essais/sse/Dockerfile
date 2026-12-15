# Le serveur d'essai SSE de #157, hors du produit — `README.md`, à côté.
#
# python:3.13-slim → 3.13.18, Debian trixie (empreinte de l'index multi-architecture, relevée le
# 15 décembre 2026 par `docker buildx imagetools inspect python:3.13-slim`). Épinglée par empreinte
# comme toute image tirée (cadrage §13.10) ; Dependabot ne suit pas ce dossier.
FROM python:3.13-slim@sha256:168d3a5d10f2152f8e8d77b6843ac82c22a846cfefeef7afdf9aa630404e82a7

# Le journal des événements vit sur un volume nommé monté sur `/donnees` : un volume neuf est
# initialisé depuis l'image et hérite de ce propriétaire — le serveur y écrit sans tourner en root.
RUN mkdir /donnees && chown 10001:10001 /donnees
USER 10001:10001

COPY serveur.py /app/serveur.py
CMD ["python", "/app/serveur.py"]
