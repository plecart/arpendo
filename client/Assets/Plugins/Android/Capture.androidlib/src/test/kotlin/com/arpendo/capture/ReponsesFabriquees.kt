package com.arpendo.capture

import org.json.JSONObject

/** Le corps d'un `POST /v1/positions` appliqué (`api/README.md`, « Territoire ») ; [captures], en JSON. */
internal fun corpsDUnLot(tuiles: Int = 1, captures: String = "") =
    """{"captures":[$captures],"trop_rapide":false,"tuiles":$tuiles,"score":100}"""

/** Un lot appliqué. */
internal fun succes(tuiles: Int = 1, captures: String = "", dateServeurMs: Long? = null) =
    ReponseAuthentifiee.Recue(Echange(Issue.Succes, JSONObject(corpsDUnLot(tuiles, captures)), dateServeurMs = dateServeurMs))

/** Un échec constaté. */
internal fun panne(issue: Issue = Issue.PasDeReseau) = ReponseAuthentifiee.Recue(Echange(issue))

/** Un refus que l'api signe de [code]. */
internal fun refus(code: String, issue: Issue = Issue.AutreStatut) = ReponseAuthentifiee.Recue(Echange(issue, raison = code))
