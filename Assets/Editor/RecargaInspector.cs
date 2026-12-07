using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class RecargaInspector
{
    private const string ClaveSeleccion = "FPS.Inspector.SeleccionAntesDeRecarga";

    static RecargaInspector()
    {
        if (Application.isBatchMode) return;
        AssemblyReloadEvents.beforeAssemblyReload += PrepararRecarga;
        EditorApplication.playModeStateChanged += AlCambiarModoJuego;
        EditorApplication.delayCall += ActualizarInspector;
    }

    private static void PrepararRecarga()
    {
        ActiveEditorTracker inspector = ActiveEditorTracker.sharedTracker;
        if (inspector.isLocked) return;

        Object[] seleccion = Selection.objects;
        Object[] recursos = seleccion.Where(objeto => objeto != null && EditorUtility.IsPersistent(objeto)).ToArray();
        if (!EditorApplication.isPlaying && seleccion.Length != recursos.Length)
        {
            var ids = seleccion.Where(objeto => objeto != null && !EditorUtility.IsPersistent(objeto))
                .Select(objeto => GlobalObjectId.GetGlobalObjectIdSlow(objeto).ToString());
            SessionState.SetString(ClaveSeleccion, string.Join("\n", ids));
        }

        // Los editores de la escena deben soltar sus objetivos antes de que Unity los reconstruya.
        if (seleccion.Length != recursos.Length) Selection.objects = recursos;
        inspector.ForceRebuild();
    }

    private static void AlCambiarModoJuego(PlayModeStateChange cambio)
    {
        if (cambio == PlayModeStateChange.EnteredEditMode)
            EditorApplication.delayCall += ActualizarInspector;
    }

    private static void ActualizarInspector()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        ActiveEditorTracker inspector = ActiveEditorTracker.sharedTracker;
        if (inspector.isLocked) return;

        string guardada = SessionState.GetString(ClaveSeleccion, "");
        SessionState.EraseString(ClaveSeleccion);
        if (guardada.Length > 0 && Selection.objects.All(objeto => objeto != null && EditorUtility.IsPersistent(objeto)))
        {
            var seleccion = new List<Object>(Selection.objects);
            foreach (string id in guardada.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!GlobalObjectId.TryParse(id, out GlobalObjectId identificador)) continue;
                Object objeto = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(identificador);
                if (objeto != null && !seleccion.Contains(objeto)) seleccion.Add(objeto);
            }
            Selection.objects = seleccion.ToArray();
        }

        if (inspector.activeEditors.Any(editor => editor == null || editor.target == null))
            inspector.ForceRebuild();
    }
}
