#if UNITY_2019_4_OR_NEWER
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace YooAsset.Editor
{
    /// <summary>组织热更新构建流程，通过可选工具执行与插件相关的步骤。</summary>
    internal class AppScriptableBuildPipelineViewer : AppBuildPipeViewerBase
    {
        //////////////////////////////////////////////////////////////////////////
        /// AppBuildPipeViewerBase:override

        /// <summary>
        /// 执行构建
        /// </summary>
        protected override void ExecuteBuild()
        {
            // Play 期间两个 DLL 收集组被关闭，不能用此时的收集结果发布热更资源。
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("请退出 Play 后再构建热更新资源。");
                return;
            }

            // 构建按钮通过 delayCall 调度，切换模式过程中可能已关闭插件回调。
            if (!AppConfig.HybridClrEnabled || !_buildTools.Enabled)
            {
                Debug.LogError("热更新构建已停用，请确认代码运行模式。");
                return;
            }

            if (_appBuildSettings.appBuildOption == AppBuildOption.None)
            {
                return;
            }

            switch (_appBuildSettings.appBuildOption)
            {
                case AppBuildOption.BuildScript:
                    if (!_buildTools.CheckAccessMissingMetadata())
                    {
                        Debug.unityLogger.LogError("BuildPiepeline", $"热更新代码引用了被裁切的类,应执行Build Application流程");
                        return;
                    }

                    if (CheckScriptPathExsist())
                    {
                        Debug.unityLogger.Log($"CheckScriptPathExsist Success");
                    }
                    else
                    {
                        Debug.unityLogger.LogError("CheckScriptPathExsist", $"CheckScriptPathExsist Failed");
                        return;
                    }

                    break;
                case AppBuildOption.BuildApplication:
                    if (CheckScriptPathExsist())
                    {
                        Debug.unityLogger.Log($"CheckScriptPathExsist Success");
                    }
                    else
                    {
                        Debug.unityLogger.LogError("CheckScriptPathExsist", $"CheckScriptPathExsist Failed");
                        return;
                    }

                    if (_appBuildSettings.AssetPackages == null || _appBuildSettings.AssetPackages.Count == 0)
                    {
                        Debug.unityLogger.LogError("BuildPiepeline", $"_appBuildSettings.AssetPackages ==Null or empty");
                        return;
                    }

                    break;
                case AppBuildOption.BuildAll:
                    if (!_buildTools.CheckAccessMissingMetadata())
                    {
                        Debug.unityLogger.LogError("BuildPiepeline", $"热更新代码引用了被裁切的类,应执行Build Application流程");
                        return;
                    }

                    if (CheckScriptPathExsist())
                    {
                        Debug.unityLogger.Log($"CheckScriptPathExsist Success");
                    }
                    else
                    {
                        Debug.unityLogger.LogError("CheckScriptPathExsist", $"CheckScriptPathExsist Failed");
                        return;
                    }
                    
                    if (_appBuildSettings.AssetPackages == null || _appBuildSettings.AssetPackages.Count == 0)
                    {
                        Debug.unityLogger.LogError("BuildPiepeline", $"_appBuildSettings.AssetPackages ==Null or empty");
                        return;
                    }

                    break;
                case AppBuildOption.BuildAsset:
                    if (_appBuildSettings.AssetPackages == null || _appBuildSettings.AssetPackages.Count == 0)
                    {
                        Debug.unityLogger.LogError("BuildPiepeline", $"_appBuildSettings.AssetPackages ==Null or empty");
                        return;
                    }
                    break;
            }

            StartBuild();
        }


        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 构建窗口当前选中的打包设置。
        private readonly AppBuildSettings _appBuildSettings;

        // 与本次窗口视图绑定，程序集重载后由窗口重新选择实现。
        private readonly IHybridBuildTools _buildTools;

        // 构建成功后写入运行时配置的包名与版本。
        private Dictionary<string,string> RuntimePackages;

        /// <summary>将当前目标和构建设置绑定到窗口选定的热更新工具。</summary>
        public AppScriptableBuildPipelineViewer(BuildTarget buildTarget,
            AppBuildSettings appBuildSettings, VisualElement parent, IHybridBuildTools buildTools)
            : base(EBuildPipeline.ScriptableBuildPipeline, buildTarget, appBuildSettings, parent)
        {
            _appBuildSettings = appBuildSettings;
            _buildTools = buildTools;
            RuntimePackages=new Dictionary<string, string>();
        }

        bool BuildApplication()
        {
            var activeBuildTarget = EditorUserBuildSettings.activeBuildTarget;

            switch (activeBuildTarget)
            {
                case BuildTarget.Android:
                    return _buildTools.BuildAPK(_appBuildSettings.GetBuildOutputPath(),
                        _appBuildSettings.GetCurrentVersion(true));
            }

            return false;
        }

        /// <summary>
        /// 确认是否存在AOT补充Dll路径和HotUpdatePath路径
        /// </summary>
        bool CheckScriptPathExsist()
        {
            if (string.IsNullOrEmpty(_appBuildSettings.ScriptPackageName))
            {
                Debug.unityLogger.LogError("CheckScriptPathExsist", $"ScriptPackageName == Null ");
                return false;
            }

            bool hasPatchedAOTDLLPath = false;
            bool hasHotUpdateDllPath = false;

            var patchedAOTDLLPathGUID = AssetDatabase.AssetPathToGUID(_appBuildSettings.PatchedAOTDLLCollectPath);
            var hotUpdateDLLPathGUID = AssetDatabase.AssetPathToGUID(_appBuildSettings.HotUpdateDLLCollectPath);

            var buildPackage =
                AssetBundleCollectorSettingData.Setting.GetPackage(_appBuildSettings.ScriptPackageName);
            foreach (var group in buildPackage.Groups)
            {
                foreach (var collector in group.Collectors)
                {
                    Debug.unityLogger.Log($"正在遍历CollectorPath ==> {collector.CollectorGUID}");
                    if (string.Equals(patchedAOTDLLPathGUID, collector.CollectorGUID))
                    {
                        hasPatchedAOTDLLPath = true;
                        Debug.unityLogger.Log($"hasPatchedAOTDLLPath == CollectorGUID ==> {patchedAOTDLLPathGUID}");
                    }
                    else if (string.Equals(hotUpdateDLLPathGUID, collector.CollectorGUID))
                    {
                        hasHotUpdateDllPath = true;
                        Debug.unityLogger.Log($"hasPatchedAOTDLLPath == CollectorGUID ==> {collector.CollectorGUID}");
                    }
                }
            }

            return hasPatchedAOTDLLPath && hasHotUpdateDllPath;
        }

        /// <summary>
        /// 本地打包的Packages和版本
        /// </summary>
        /// <param name="packages"></param>
        void StartBuild()
        {
            switch (_appBuildSettings.appBuildOption)
            {
                case AppBuildOption.BuildAll:
                    foreach (var assetPackage in _appBuildSettings.AssetPackages)
                    {
                        if (!BuildScriptPackage())
                        {
                            return;
                        }


                        if (!BuildAsset(assetPackage))
                        {
                            return;
                        }
                        
                    }

                    break;
                case AppBuildOption.BuildApplication:
                    if (!BuildApplication())
                    {
                        return;
                    }

                    if (!BuildScriptPackage())
                    {
                        return;
                    }

                    foreach (var assetPackage in _appBuildSettings.AssetPackages)
                    {
                        if (!BuildAsset(assetPackage))
                        {
                            return;
                        }
                    }

                    break;
                case AppBuildOption.BuildAsset:
                    foreach (var assetPackage in _appBuildSettings.AssetPackages)
                    {
                        if (!BuildAsset(assetPackage))
                        {
                            return;
                        }
                    }

                    break;
                case AppBuildOption.BuildScript:
                    if (!BuildScriptPackage())
                    {
                        return;
                    }
                    break;
            }

            BuildFinish();
        }

        void UpdatePackageVersion(string packageName,int version)
        {
            if (!RuntimePackages.ContainsKey(packageName))
            {
                RuntimePackages.Add(
                    packageName,
                    version.ToString());
            }
            else
            {
                RuntimePackages[packageName] =
                    version.ToString();
            }
        }
        void BuildFinish()
        {
            if (string.IsNullOrEmpty(_appBuildSettings.RuntimeSettings.Packages))
            {
                RuntimePackages = new Dictionary<string, string>();
            }
            else
            {
                RuntimePackages = JsonConvert.DeserializeObject<Dictionary<string,string>>(_appBuildSettings.RuntimeSettings.Packages);

            }
            switch (_appBuildSettings.appBuildOption)
            {
                case AppBuildOption.BuildAsset:
                    foreach (var assetPackage in _appBuildSettings.AssetPackages)
                    {
                        UpdatePackageVersion(assetPackage, _appBuildSettings.AssetBuildVersion);
                    }

                    _appBuildSettings.AssetBuildVersion++;
                    break;
                case AppBuildOption.BuildScript:

                    UpdatePackageVersion(_appBuildSettings.ScriptPackageName,_appBuildSettings.ScriptBuildVersion);

                    _appBuildSettings.ScriptBuildVersion++;
                    break;
                case AppBuildOption.BuildAll:
                    UpdatePackageVersion(_appBuildSettings.ScriptPackageName,_appBuildSettings.ScriptBuildVersion);
                    _appBuildSettings.ScriptBuildVersion++;
                    
                    foreach (var assetPackage in _appBuildSettings.AssetPackages)
                    {
                        UpdatePackageVersion(assetPackage, _appBuildSettings.AssetBuildVersion);
                    }

                    _appBuildSettings.AssetBuildVersion++;
                    break;
                case AppBuildOption.BuildApplication:
                    //为了保证一次打包所有的包Release版本一致，应该在打完所有包之后增加Release版本
                    _appBuildSettings.RuntimeSettings.ReleaseBuildVersion =
                        _appBuildSettings.ReleaseBuildVersion;
                    _appBuildSettings.ReleaseBuildVersion++;
                    
                    UpdatePackageVersion(_appBuildSettings.ScriptPackageName,_appBuildSettings.ScriptBuildVersion);
                    _appBuildSettings.ScriptBuildVersion++;
                    
                    foreach (var assetPackage in _appBuildSettings.AssetPackages)
                    {
                        UpdatePackageVersion(assetPackage, _appBuildSettings.AssetBuildVersion);
                    }

                    _appBuildSettings.AssetBuildVersion++;
                    break;
            }

            var json =JsonConvert.SerializeObject(RuntimePackages);
            _appBuildSettings.RuntimeSettings.Packages = json;
            
            json = JsonConvert.SerializeObject(_appBuildSettings.RuntimeSettings);
            File.WriteAllText(Path.Combine(_appBuildSettings.buildOutputPath, "RuntimeSettings.json"), json);

            EditorUtility.SetDirty(_appBuildSettings.RuntimeSettings);
            EditorUtility.RevealInFinder(_appBuildSettings.GetBuildOutputPath());
        }

        bool BuildScriptPackage()
        {
            HybridScriptableBuildParameters buildParameters = new HybridScriptableBuildParameters();
            buildParameters.PatchedAOTDLLCollectPath = _appBuildSettings.PatchedAOTDLLCollectPath;
            buildParameters.HotUpdateDLLCollectPath = _appBuildSettings.HotUpdateDLLCollectPath;
            buildParameters.BuildOutputRoot = _appBuildSettings.GetBuildOutputPath();

            //打包后的拷贝目录,有需求可以自行更改,建议不要设置StreamingAsset，会随包打出
            buildParameters.BuildinFileRoot = AssetBundleBuilderHelper.GetStreamingAssetsRoot();
            buildParameters.BuildTarget = BuildTarget;
            buildParameters.PackageName = _appBuildSettings.ScriptPackageName;
            buildParameters.BuildBundleType = (int) EBuildBundleType.RawBundle;
            buildParameters.BuildPipeline = nameof(EBuildPipeline.RawFileBuildPipeline);
            buildParameters.PackageVersion = _appBuildSettings.ScriptBuildVersion.ToString();

            buildParameters.EnableSharePackRule = true;
            buildParameters.VerifyBuildingResult = true;
            buildParameters.FileNameStyle = _appBuildSettings.assetFileNameStyle;
            buildParameters.BuildinFileCopyOption = _appBuildSettings.assetBuildinFileCopyOption;
            buildParameters.BuildinFileCopyParams = _appBuildSettings.assetBuildinFileCopyParams;
            buildParameters.CompressOption = _appBuildSettings.assetCompressOption;
            buildParameters.ClearBuildCacheFiles = _appBuildSettings.isClearBuildCache;
            buildParameters.UseAssetDependencyDB = _appBuildSettings.isUseAssetDependDB;
            buildParameters.EncryptionServices = CreateEncryptionInstance();

            return _buildTools.BuildScriptPackage(buildParameters);
        }

        bool BuildAsset(string packageName)
        {
            ScriptableBuildParameters buildParameters = new ScriptableBuildParameters();
            buildParameters.BuildOutputRoot = _appBuildSettings.GetBuildOutputPath();
            
            buildParameters.BuildinFileRoot = AssetBundleBuilderHelper.GetStreamingAssetsRoot();
            buildParameters.BuildPipeline = BuildPipeline.ToString();
            buildParameters.BuildBundleType = (int) EBuildBundleType.AssetBundle;
            buildParameters.BuildTarget = BuildTarget;
            buildParameters.PackageName = packageName;
            buildParameters.PackageVersion = _appBuildSettings.AssetBuildVersion.ToString();
            buildParameters.EnableSharePackRule = true;
            buildParameters.VerifyBuildingResult = true;
            buildParameters.FileNameStyle = _appBuildSettings.assetFileNameStyle;
            buildParameters.BuildinFileCopyOption = _appBuildSettings.assetBuildinFileCopyOption;
            buildParameters.BuildinFileCopyParams = _appBuildSettings.assetBuildinFileCopyParams;
            buildParameters.CompressOption = _appBuildSettings.assetCompressOption;
            buildParameters.CompressOption = _appBuildSettings.assetCompressOption;
            buildParameters.ClearBuildCacheFiles = _appBuildSettings.isClearBuildCache;
            buildParameters.UseAssetDependencyDB = _appBuildSettings.isUseAssetDependDB;
            buildParameters.EncryptionServices = CreateEncryptionInstance();

            ScriptableBuildPipeline pipeline = new ScriptableBuildPipeline();
            var buildResult = pipeline.Run(buildParameters, true);
            return buildResult.Success;
        }


        /// <summary>
        /// 内置着色器资源包名称
        /// 注意：和自动收集的着色器资源包名保持一致！
        /// </summary>
        private string GetBuiltinShaderBundleName(string packageName)
        {
            var uniqueBundleName = AssetBundleCollectorSettingData.Setting.UniqueBundleName;
            var packRuleResult = DefaultPackRule.CreateShadersPackRuleResult();
            return packRuleResult.GetBundleName(packageName, uniqueBundleName); //todo
        }
    }
}
#endif