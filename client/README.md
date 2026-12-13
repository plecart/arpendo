# Client Unity d'Arpendo

Le client Android d'Arpendo : un projet Unity 6.3 en URP, avec le SDK Mapbox pour Unity. Ses
décisions vivent dans les ADR `client-01` à `client-08` (`documents/adr/`).

## Éditeur

Unity **6000.3.30f1** et son module Android : la version de `ProjectSettings/ProjectVersion.txt`.

## Le SDK Mapbox

Le manifeste (`Packages/manifest.json`) résout le SDK par son URL git, à l'étiquette `v3.2.0` ;
`Packages/packages-lock.json` en fige le commit. Rien du SDK n'entre dans le dépôt : chaque clone et
chaque worktree le tire du dépôt public de Mapbox au premier import, puis du cache d'Unity.
