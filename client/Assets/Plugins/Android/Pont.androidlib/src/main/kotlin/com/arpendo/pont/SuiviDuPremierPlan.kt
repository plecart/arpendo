package com.arpendo.pont

import android.app.Activity
import android.app.Application
import android.os.Bundle

/**
 * Le premier plan de l'app, lu au cycle de vie de l'activité d'Unity : [changer] reçoit vrai quand elle
 * redevient visible, faux quand elle ne l'est plus. Démarrée et arrêtée, pas reprise et mise en pause :
 * sous la feuille de Google ou une demande d'autorisation, le joueur est toujours dans l'app.
 *
 * L'app a d'autres activités, celle de Credential Manager : [activite] seule compte. Les rappels de
 * `Activity` n'existent que depuis l'API 29 (`api-versions.xml` du SDK), d'où ceux d'`Application`
 * (minSdk 26). Ils arrivent sur le fil principal.
 */
internal class SuiviDuPremierPlan(
    private val activite: Activity,
    private val changer: (Boolean) -> Unit,
) : Application.ActivityLifecycleCallbacks {

    override fun onActivityStarted(activity: Activity) = dire(activity, true)

    override fun onActivityStopped(activity: Activity) = dire(activity, false)

    private fun dire(activity: Activity, visible: Boolean) {
        if (activity === activite) changer(visible)
    }

    override fun onActivityCreated(activity: Activity, savedInstanceState: Bundle?) = Unit
    override fun onActivityResumed(activity: Activity) = Unit
    override fun onActivityPaused(activity: Activity) = Unit
    override fun onActivitySaveInstanceState(activity: Activity, outState: Bundle) = Unit
    override fun onActivityDestroyed(activity: Activity) = Unit
}
