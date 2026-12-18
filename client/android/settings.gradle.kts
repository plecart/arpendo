// Le harnais des bibliothèques Android du client (ADR client-06, décision 2) : il construit et teste
// sans Unity les dossiers .androidlib d'Assets/Plugins/Android/, inclus là où ils vivent.
pluginManagement {
    repositories {
        google()
        mavenCentral()
    }
}

dependencyResolutionManagement {
    repositoriesMode = RepositoriesMode.FAIL_ON_PROJECT_REPOS
    repositories {
        google()
        mavenCentral()
    }
}

rootProject.name = "arpendo-android"

include(":capture")
project(":capture").projectDir = file("../Assets/Plugins/Android/Capture.androidlib")

include(":pont")
project(":pont").projectDir = file("../Assets/Plugins/Android/Pont.androidlib")
