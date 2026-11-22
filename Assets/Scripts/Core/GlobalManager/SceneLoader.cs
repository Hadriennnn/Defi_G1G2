using UnityEngine;
using UnityEngine.SceneManagement;

/*
 * RÉSUMÉ : Gestionnaire centralisé et statique pour toutes les transitions de scènes.
 * Accessible depuis n'importe quelle scène (Menu, Gameplay, Écran de Fin) sans nécessiter de GameObject.
 */
public static class SceneLoader
{
    // Noms exacts des scènes enregistrées dans File > Build Settings
    public const string MAIN_MENU_SCENE = "MainMenu";
    public const string GAMEPLAY_SCENE = "Gameplay"; 

    public static void LoadMainMenu()
    {
        LoadScene(MAIN_MENU_SCENE);
    }

    public static void LoadGameplay()
    {
        LoadScene(GAMEPLAY_SCENE);
    }

    public static void ReloadCurrentScene()
    {
        string currentSceneName = SceneManager.GetActiveScene().name;
        LoadScene(currentSceneName);
    }

    public static void LoadScene(string sceneName)
    {
        // Sécurité indispensable : on remet toujours le temps à 1 avant de changer de scène
        // (au cas où le jeu était en pause ou figé sur un écran de Game Over)
        Time.timeScale = 1f;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"[SceneLoader] Impossible de charger la scène '{sceneName}'. Vérifie son orthographe et assure-toi qu'elle est bien ajoutée dans File > Build Settings !");
            return;
        }

        Debug.Log($"[SceneLoader] Chargement de la scène : {sceneName}");
        SceneManager.LoadScene(sceneName);
    }

    public static void QuitGame()
    {
        Debug.Log("[SceneLoader] Fermeture du jeu demandée.");
        Time.timeScale = 1f;

#if UNITY_EDITOR
        // Permet de tester le bouton Quitter directement dans l'éditeur Unity
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}