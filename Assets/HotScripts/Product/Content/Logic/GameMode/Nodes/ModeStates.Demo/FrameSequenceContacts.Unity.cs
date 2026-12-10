using ActKit.Sensing;
using UnityEngine;

namespace Xease.CoreGame
{
    /// <summary>通过 Gizmos 绘制序列帧对练的当前攻击框与身体框，由各视图的 Gizmos 开关控制显示。</summary>
    internal sealed partial class FrameSequenceContacts
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 同场角色共用一个绘制层，重入 Playing 时继续使用。
        private ContactDebugOverlay _debugOverlay;

        partial void SyncDebugOverlay()
        {
            if (!UnityEngine.Debug.isDebugBuild || !G.IsDev || _world.Bodies.Count == 0)
            {
                ReleaseDebugOverlay();
                return;
            }
            if (_debugOverlay != null)
                return;

            // 双方在同一个像素判定平面，各自的视图根节点给出脚底的世界坐标和绘制深度。
            var actor = (Actor)_world.Bodies[0].Owner;
            _debugOverlay = new GameObject("ActKit Contact Boxes").AddComponent<ContactDebugOverlay>();
            _debugOverlay.Visible = false;
            _debugOverlay.Bind(_world, actor.PixelsPerUnit, body => ((Actor)body.Owner).View.Instance.transform.position);
            _debugOverlay.SetChannelColor(AttackChannel, new Color(1f, .3f, .25f, .9f));
            _debugOverlay.SetChannelColor(HurtChannel, new Color(.3f, .65f, 1f, .9f));
        }

        partial void ReleaseDebugOverlay()
        {
            if (_debugOverlay == null)
                return;

            var root = _debugOverlay.gameObject;
            root.SetActive(false);
            if (Application.isPlaying)
                Object.Destroy(root);
            else
                Object.DestroyImmediate(root);
            _debugOverlay = null;
        }
    }
}
