package com.arpendo.capture

import org.json.JSONObject
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotEquals
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertThrows
import org.junit.Assert.assertTrue
import org.junit.Test
import java.lang.reflect.Modifier
import java.time.Instant
import java.util.UUID

/** Un lot de positions, au contrat de `POST /v1/positions` (`api/README.md`, « Territoire »). */
class LotTest {

    @Test
    fun le_corps_d_un_lot_est_celui_que_lit_le_serveur() {
        val lot = Lot(
            listOf(
                fabriquee(instantMs = 54_877, margeM = 12.5f),
                fabriquee(instantMs = 60_000, margeM = 10f, simulee = true),
            ),
        )

        val corps = JSONObject(lot.corps(maintenantMs = 60_000, heureMs = HEURE_MS)!!.toString())

        assertEquals(setOf("id", "sent_at", "points"), cles(corps))
        assertEquals("un UUID", corps.getString("id"), UUID.fromString(corps.getString("id")).toString())
        assertEquals("2026-12-29T10:00:00.000Z", corps.get("sent_at"))
        val points = corps.getJSONArray("points").run { List(length()) { getJSONObject(it) } }
        assertEquals(
            listOf(
                listOf("2026-12-29T09:59:54.877Z", PARIS.latitude, PARIS.longitude, 12.5, false),
                listOf("2026-12-29T10:00:00.000Z", PARIS.latitude, PARIS.longitude, 10.0, true),
            ),
            points.map {
                assertEquals(setOf("recorded_at", "latitude", "longitude", "accuracy", "is_mock"), cles(it))
                listOf(it.get("recorded_at"), nombre(it, "latitude"), nombre(it, "longitude"), nombre(it, "accuracy"), it.get("is_mock"))
            },
        )
    }

    @Test
    fun un_reessai_garde_l_identifiant_et_les_points_et_refait_les_dates() {
        val lot = Lot(listOf(fabriquee(instantMs = 1_000)))

        val premier = lot.corps(maintenantMs = 2_000, heureMs = HEURE_MS)!!
        // Dix secondes plus tard, et l'heure du téléphone avancée d'une heure entre-temps.
        val second = lot.corps(maintenantMs = 12_000, heureMs = HEURE_MS + 3_610_000)!!

        assertEquals(premier.get("id"), second.get("id"))
        assertEquals("2026-12-29T11:00:10.000Z", second.get("sent_at"))
        assertEquals("l'âge du point", listOf(1_000L, 11_000L), listOf(premier, second).map(::ageMs))
        assertNotEquals("un autre lot", premier.get("id"), Lot(listOf(fabriquee(instantMs = 1_000))).corps(2_000, HEURE_MS)!!.get("id"))
    }

    @Test
    fun un_lot_porte_de_1_a_300_points() {
        for (nombre in listOf(1, 300)) assertEquals(nombre, points(Lot(positions(nombre))).length())
        for (nombre in listOf(0, 301)) assertThrows("$nombre", IllegalArgumentException::class.java) { Lot(positions(nombre)) }
    }

    @Test
    fun trois_cents_points_de_longueur_maximale_tiennent_sous_64_Kio() {
        // Les textes les plus longs d'un Double et d'un Float dans leurs bornes : 17 chiffres et un
        // exposant à trois ; la marge, un Float devenu Double, en a autant.
        val longue = Position(-1.2345678901234567E-100, -1.2345678901234567E-100, 1.2345678E-10f, instantMs = 0, simulee = false)

        val octets = Lot(List(300) { longue }).corps(maintenantMs = 1, heureMs = HEURE_MS)!!.toString().toByteArray()

        assertTrue("les coordonnées les plus longues", octets.decodeToString().contains("-1.2345678901234567E-100"))
        assertTrue("${octets.size} octets", octets.size < 65_536)
    }

    @Test
    fun les_points_trop_vieux_se_retirent_sans_changer_l_identifiant() {
        val lot = Lot(positions(3))

        val reste = lot.apres(limiteMs = 1_000)!!

        assertEquals(lot.corps(0, HEURE_MS)!!.get("id"), reste.corps(0, HEURE_MS)!!.get("id"))
        assertEquals(1, points(reste).length())
        assertEquals(2_000L, reste.dernierInstantMs)
        assertNull("aucun ne reste", lot.apres(limiteMs = 2_000))
    }

    @Test
    fun un_lot_n_a_plus_de_corps_a_la_fin_de_la_partie_a_5_min_de_son_premier_point_ni_annule() {
        class Cas(val nom: String, val finInstantMs: Long?, val limiteMs: Long)

        for (cas in listOf(Cas("sans fin posée", null, 301_000), Cas("la fin avant 5 min", 100_000, 100_000), Cas("la fin après", 900_000, 301_000))) {
            val lot = Lot(listOf(fabriquee(instantMs = 1_000), fabriquee(instantMs = 90_000)))
            cas.finInstantMs?.let { lot.finInstantMs = it }

            assertNotNull(cas.nom, lot.corps(cas.limiteMs - 1, HEURE_MS))
            assertNull(cas.nom, lot.corps(cas.limiteMs, HEURE_MS))
            lot.annuler()
            assertNull("${cas.nom}, annulé", lot.corps(1_000, HEURE_MS))
        }
    }

    // Un fil écrit, un autre lit : la garantie est dans la forme, qu'aucune attente ne prouverait.
    @Test
    fun ce_qui_change_dans_un_lot_se_voit_d_un_fil_a_l_autre() {
        val variables = Lot::class.java.declaredFields.filterNot { Modifier.isFinal(it.modifiers) }

        assertEquals(listOf("finInstantMs"), variables.map { it.name })
        assertTrue(variables.all { Modifier.isVolatile(it.modifiers) })
    }

    @Test
    fun le_texte_d_un_lot_ne_porte_aucune_coordonnee() {
        val texte = Lot(listOf(fabriquee(instantMs = 0))).toString()

        for (secret in listOf("48.86745", "2.3635")) assertFalse(texte, texte.contains(secret))
    }

    private fun positions(nombre: Int) = List(nombre) { fabriquee(instantMs = it * 1_000L) }

    private fun points(lot: Lot) = lot.corps(maintenantMs = 0, heureMs = HEURE_MS)!!.getJSONArray("points")

    // org.json écrit et relit 10.0 comme 10 ; le serveur lit l'un et l'autre en nombre.
    private fun nombre(objet: JSONObject, cle: String) = (objet.get(cle) as Number).toDouble()

    private fun cles(objet: JSONObject) = objet.keys().asSequence().toSet()

    private fun ageMs(corps: JSONObject) =
        Instant.parse(corps.getString("sent_at")).toEpochMilli() -
            Instant.parse(corps.getJSONArray("points").getJSONObject(0).getString("recorded_at")).toEpochMilli()

    private companion object {
        val HEURE_MS = Instant.parse("2026-12-29T10:00:00Z").toEpochMilli()
    }
}
