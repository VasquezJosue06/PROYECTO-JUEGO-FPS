using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class SolicitudConstruccionDustbowlTF2
{
    static SolicitudConstruccionDustbowlTF2() { EditorApplication.update += RevisarSolicitud; }

    static void RevisarSolicitud()
    {
        const string request = "Temp/DustbowlBuild.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        Directory.CreateDirectory("Temp");
        File.Move(request, "Temp/DustbowlBuild.consumed." + DateTime.UtcNow.Ticks);
        try
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                File.WriteAllText("Temp/DustbowlBuild.result", "CANCELLED: se conservaron las escenas abiertas sin cambios.");
                return;
            }
            ConfiguracionDustbowlTF2.Construir();
            File.WriteAllText("Temp/DustbowlBuild.result", "SUCCESS");
        }
        catch (Exception e)
        {
            File.WriteAllText("Temp/DustbowlBuild.result", e.ToString());
            UnityEngine.Debug.LogException(e);
        }
    }
}
