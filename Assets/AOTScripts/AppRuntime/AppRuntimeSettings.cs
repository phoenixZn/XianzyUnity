using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Serialization;
using YooAsset;

/// <summary>提供启动器加载资源包所需的服务器地址、发行版本和包版本。</summary>
[CreateAssetMenu(fileName = "AppRuntimeSettings", menuName = "Scriptable Objects/AppRuntimeSettings")]
public class AppRuntimeSettings : ScriptableObject
{
    
    /// <summary>
    /// 资源服务器地址
    /// </summary>
    public string HostServerIP;
    
    /// <summary>
    /// 发行版本
    /// </summary>
    public int ReleaseBuildVersion;


    /// <summary>
    /// 所有需要加载的包名以及对应的版本
    /// </summary>
    public string Packages;
}