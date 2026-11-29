using UnityEditor;
using UnityEngine;

namespace FantaLandia.Horror.EditorTools
{
    /// <summary>
    /// L'icona del gioco (il pacco da sei di birre "641", pixel art con lo sfondo trasparente: Tools/Icona/crea_icona.py).
    /// All'apertura del progetto la imposta come icona predefinita, se non c'è già. A mano: menu FantaLandia Horror.
    /// </summary>
    [InitializeOnLoad]
    public static class GameIcon
    {
        const string Path = "Assets/_Project/Horror/UI/IconaGioco.png";

        static GameIcon() => EditorApplication.delayCall += () => Apply(false);

        [MenuItem("FantaLandia Horror/Imposta icona del gioco")]
        static void ApplyFromMenu() => Apply(true);

        static void Apply(bool force)
        {
            var importer = AssetImporter.GetAtPath(Path) as TextureImporter;
            if (importer == null) return;
            // pixel netti, niente compressione, trasparenza
            if (importer.filterMode != FilterMode.Point || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.mipmapEnabled || !importer.alphaIsTransparency)
            {
                importer.textureType = TextureImporterType.Default;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
            if (icon == null) return;
            var current = PlayerSettings.GetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, IconKind.Any);
            if (!force && current != null && current.Length > 0 && current[0] == icon) return;
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
            Debug.Log("[FantaLandia Horror] Icona del gioco impostata: " + Path);
        }
    }
}
