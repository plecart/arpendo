// Les outils d'Unity 6000.3.30f1, d'après sa page « Gradle version compatibility » : AGP 9.1.1 ici,
// Gradle 9.3.1 dans gradle/wrapper/gradle-wrapper.properties, le JDK 17 (ADR client-06, décision 4).
// Ils changent avec l'éditeur, dans le commit qui change ProjectVersion.txt.
plugins {
    id("com.android.library") version "9.1.1" apply false
}

// Les sorties d'un module restent dans le harnais, sous build/<module>/ : jamais dans son dossier
// .androidlib, sous Assets/, qu'Unity verrait.
subprojects {
    layout.buildDirectory = rootProject.layout.buildDirectory.dir(name)
}
