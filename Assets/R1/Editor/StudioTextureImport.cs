using UnityEditor;
using UnityEngine;

public sealed class StudioTextureImport : AssetPostprocessor
{
    public override uint GetVersion()=>2;
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/R1/Resources/R1/Studio/",System.StringComparison.Ordinal))return;
        var source=(TextureImporter)assetImporter;
        source.textureType=TextureImporterType.Default;source.mipmapEnabled=false;
        source.npotScale=TextureImporterNPOTScale.None;source.wrapMode=TextureWrapMode.Clamp;
        source.filterMode=FilterMode.Bilinear;source.textureCompression=TextureImporterCompression.Uncompressed;
        source.alphaIsTransparency=true;source.maxTextureSize=2048;
    }
}
