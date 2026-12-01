using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UIElements;

namespace Script.Editor.Extended.Engine.AsssetImporter
{
    /// <summary>保存 Xease 资源导入器的启用状态及项目使用的导入规则配置。</summary>
    [FilePath("ProjectSettings/XeaseImporterPreferences.asset", FilePathAttribute.Location.ProjectFolder)]
    public class XeaseImporterPreferences : ScriptableSingleton<XeaseImporterPreferences>
    {
        // 控制资源导入时是否应用项目规则，旧配置通过历史字段名读取此开关。
        [FormerlySerializedAs("enableKaboomImporter")]
        [SerializeField]
        public bool enableXeaseImporter = true;
        
        [SerializeField]
        public List<ResourceImportConfig> resourceImportConfigs = new List<ResourceImportConfig>();
        
        public void Save()
        {
            Save(true);
        }
        void OnDisable()
        {
            Save(true);
        }
        public SerializedObject GetSerializedObject()
        {
            return new SerializedObject(this);
        }
    }

    /// <summary>在项目设置中编辑 Xease 资源导入器的配置。</summary>
    class XeaseImporterPreferencesProvider : SettingsProvider
    {
        SerializedObject m_SerializedObject;
        // 设置页绑定的导入开关。
        SerializedProperty m_enableXeaseImporter;
        SerializedProperty m_resourceImportConfigs;
        internal class Styles
        {
        }

        /// <summary>创建指定路径和作用域的导入器设置页。</summary>
        public XeaseImporterPreferencesProvider(string path, SettingsScope scopes, IEnumerable<string> keywords = null) : base(path, scopes, keywords)
        {
        }

        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            m_SerializedObject = XeaseImporterPreferences.instance.GetSerializedObject();
            m_enableXeaseImporter = m_SerializedObject.FindProperty(nameof(XeaseImporterPreferences.enableXeaseImporter));
            m_resourceImportConfigs = m_SerializedObject.FindProperty("resourceImportConfigs");
        }

        public override void OnGUI(string searchContext)
        {
            m_SerializedObject.Update();
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.BeginVertical();
            EditorGUILayout.Space();
            {
                EditorGUILayout.PropertyField(m_enableXeaseImporter);
                EditorGUILayout.PropertyField(m_resourceImportConfigs);
            }
            EditorGUILayout.EndVertical();
            bool valueChanged = EditorGUI.EndChangeCheck();
            if (valueChanged)
            {
                m_SerializedObject.ApplyModifiedProperties();
                XeaseImporterPreferences.instance.Save();
            }
            
        }

        [SettingsProvider]
        public static SettingsProvider CreateTimelineProjectSettingProvider()
        {
            var provider = new XeaseImporterPreferencesProvider("Xease/AssetImporter", SettingsScope.Project, GetSearchKeywordsFromGUIContentProperties<Styles>());
            return provider;
        }
    }

}
