using UnityEditor;
using UnityEngine;

public static class SetHeightmapScale
{
    [MenuItem("Tools/Texture/Set Bumpiness to 1.0")]
    public static void SetSelectedTexturesBumpiness()
    {
        foreach (Object obj in Selection.objects)
        {
            string path = AssetDatabase.GetAssetPath(obj);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.convertToNormalmap = true;
                importer.heightmapScale = 1.0f;

                importer.SaveAndReimport();
            }
        }
    }
}