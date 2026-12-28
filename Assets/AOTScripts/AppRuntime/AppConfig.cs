using System.Collections;
using System.Collections.Generic;

public static class AppConfig
{
    /// <summary>由 HybridCLR 插件是否安装决定代码模式。编辑器 Play 始终使用 Unity 已编译的业务程序集。</summary>
    public static bool HybridClrEnabled
    {
        get
        {
#if XEASE_HYBRIDCLR
            return true;
#else
            return false;
#endif
        }
    }

    public const string HotAssetFolderName = "HotAssets";
    public const string HotUpdateDLLFolderName = "Dll_HotUpdate";
    public const string PatchedAOTDLLFolderName = "Dll_PatchedAOT";
    public static string HotUpdateDLLPath => $"{HotAssetFolderName}/{HotUpdateDLLFolderName}";
    public static string PatchedAOTDLLPath = $"{HotAssetFolderName}/{PatchedAOTDLLFolderName}";
    
    //public const string DefaultAssetPackageName = "PackPrimaryAsset";
    public const string DefaultAssetPackageName = "PackDemoAsset";
    public const string MainScriptRawPackageName = "PackMainScript";
    public const string HotDLLsTxtFileName = "HotUpdateDLLs"; //$"{AppConfig.HotDLLsTxtFileName}.txt"
}
