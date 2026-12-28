# Capture la direction g et monte deux planches de contrôle : bash outils/voir_g.sh clair ecran1,ecran2,…
S=C:/Users/pacom/AppData/Local/Temp/claude/s/710248386948/scratchpad
python directions/g/assembler_g.py >/dev/null && python outils/capturer_directions.py g --ecrans "$2" && python outils/planche.py g "$1" $S/g.png "$2"
rm -rf /c/Users/pacom/AppData/Local/Temp/capture-chrome-*
