package com.arpendo.capture

import java.util.concurrent.Executor

/** Un fil dont rien ne s'exécute avant [avancer] : bloqué, comme la session sur le réseau. */
internal class Fil : Executor {
    private val taches = ArrayDeque<Runnable>()

    val oisif get() = taches.isEmpty()

    override fun execute(tache: Runnable) {
        taches += tache
    }

    fun avancer() {
        while (true) (taches.removeFirstOrNull() ?: return).run()
    }

    companion object {
        /** Fait avancer [fils] jusqu'à ce qu'aucun n'ait plus rien à faire. */
        fun toutAvancer(vararg fils: Fil) {
            while (!fils.all { it.oisif }) fils.forEach { it.avancer() }
        }
    }
}
