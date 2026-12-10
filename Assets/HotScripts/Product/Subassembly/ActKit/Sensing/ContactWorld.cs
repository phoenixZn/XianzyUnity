using System;
using System.Collections.Generic;
using ActKit.Data;
using UnityEngine;

namespace ActKit.Sensing
{
    /// <summary>
    /// 公共的框接触管理器。登记参与者后，每个 tick 由使用方调用一次 <see cref="Tick"/>：
    /// 先快照所有参与者当前帧的框，再按配置的通道对检测相交，经注入的过滤器筛选后通知注入的监听者。
    /// 不理解通道含义和命中规则；结果只取决于登记顺序与快照，与 Unity 的 Update 执行顺序无关。
    /// </summary>
    public sealed class ContactWorld
    {
        /// <summary>指定源框与目标框各自需要匹配的通道。</summary>
        private readonly struct ChannelPair
        {
            // 源通道与目标通道按登记方向匹配。
            internal readonly string Source;
            internal readonly string Target;

            internal ChannelPair(string source, string target)
            {
                Source = source;
                Target = target;
            }
        }

        /// <summary>记录帧内框和它在本拍判定平面上的矩形。</summary>
        private readonly struct PlaneBox
        {
            // 原始框携带通道和扩展属性，Rect 用于相交检测。
            internal readonly FrameBox Box;
            internal readonly Rect Rect;

            internal PlaneBox(FrameBox box, Rect rect)
            {
                Box = box;
                Rect = rect;
            }
        }

        /// <summary>保存参与者在本拍开始时的状态与判定框，缓冲区跨拍复用。</summary>
        private sealed class Snapshot
        {
            // 检测统一使用这一拍采集的启用标志、纵深和框。
            internal BoxBody Body;
            internal bool Active;
            internal float Depth;
            internal readonly List<PlaneBox> Boxes = new List<PlaneBox>();
        }

        // 可选的游戏规则与接收接触通知的上层对象。
        private readonly IContactFilter filter;
        private readonly IContactListener listener;
        // 通道对与参与者的登记顺序决定检测顺序。
        private readonly List<ChannelPair> pairs = new List<ChannelPair>();
        private readonly List<BoxBody> bodies = new List<BoxBody>();
        // 与 bodies 下标对齐；长度只增不减，超出 bodies.Count 的部分闲置。
        private readonly List<Snapshot> snapshots = new List<Snapshot>();
        // Tick 期间的登记与注销先记在这里，Tick 结束后按顺序生效。
        private readonly List<BoxBody> pendingRegister = new List<BoxBody>();
        private readonly HashSet<BoxBody> pendingUnregister = new HashSet<BoxBody>();
        // 检测与回调期间保留快照，并推迟参与者列表的结构变动。
        private bool ticking;

        /// <summary>
        /// <paramref name="filter"/> 可为 null，表示所有几何相交都算数；<paramref name="listener"/> 必须提供。
        /// </summary>
        public ContactWorld(IContactFilter filter, IContactListener listener)
        {
            this.filter = filter;
            this.listener = listener ?? throw new ArgumentNullException(nameof(listener));
        }

        /// <summary>按登记顺序排列的参与者。Tick 期间的登记与注销要到 Tick 结束后才反映在此。</summary>
        public IReadOnlyList<BoxBody> Bodies => bodies;

        /// <summary>
        /// 增加一组检测：<paramref name="sourceChannel"/> 的框与其他参与者 <paramref name="targetChannel"/> 的框相交时产生接触。
        /// 两个通道可以相同（如推挤）。通道对按添加顺序检测，重复添加抛出异常。
        /// </summary>
        public void AddChannelPair(string sourceChannel, string targetChannel)
        {
            if (string.IsNullOrEmpty(sourceChannel)) throw new ArgumentException("通道不能为空", nameof(sourceChannel));
            if (string.IsNullOrEmpty(targetChannel)) throw new ArgumentException("通道不能为空", nameof(targetChannel));
            if (ticking) throw new InvalidOperationException("不能在 Tick 期间修改通道对");
            foreach (var pair in pairs)
                if (pair.Source == sourceChannel && pair.Target == targetChannel)
                    throw new ArgumentException("通道对已存在：" + sourceChannel + " → " + targetChannel);
            pairs.Add(new ChannelPair(sourceChannel, targetChannel));
        }

        /// <summary>登记参与者。Tick 期间登记的参与者从下一个 tick 开始参与检测。</summary>
        public void Register(BoxBody body)
        {
            if (body == null) throw new ArgumentNullException(nameof(body));
            if (ticking)
            {
                if (pendingUnregister.Remove(body)) return;
                if (!bodies.Contains(body) && !pendingRegister.Contains(body)) pendingRegister.Add(body);
                return;
            }
            if (bodies.Contains(body)) throw new InvalidOperationException("参与者已登记");
            bodies.Add(body);
        }

        /// <summary>注销参与者，返回它此前是否已登记。Tick 期间注销时，它在本 tick 余下的检测中立即失效。</summary>
        public bool Unregister(BoxBody body)
        {
            if (body == null) return false;
            if (!ticking) return bodies.Remove(body);
            if (pendingRegister.Remove(body)) return true;
            return bodies.Contains(body) && pendingUnregister.Add(body);
        }

        /// <summary>
        /// 执行一次检测。对每组通道对，按登记顺序遍历有序参与者对 (A, B)，A ≠ B；
        /// 按框的声明顺序找出第一对相交且被过滤器接受的框并通知监听者。每组通道对中，每个有序参与者对每 tick 至多通知一次。
        /// </summary>
        public void Tick()
        {
            if (ticking) throw new InvalidOperationException("ContactWorld.Tick 不可重入");
            ticking = true;
            try
            {
                Capture();
                foreach (var pair in pairs)
                {
                    for (int i = 0; i < bodies.Count; i++)
                    {
                        var source = snapshots[i];
                        if (!source.Active) continue;
                        for (int j = 0; j < bodies.Count; j++)
                        {
                            if (i == j) continue;
                            var target = snapshots[j];
                            if (!target.Active || pendingUnregister.Contains(target.Body)) continue;
                            if (pendingUnregister.Contains(source.Body)) break;
                            Probe(pair, source, target);
                        }
                    }
                }
            }
            finally
            {
                ticking = false;
                ApplyPending();
            }
        }

        private void Capture()
        {
            while (snapshots.Count < bodies.Count) snapshots.Add(new Snapshot());
            for (int i = 0; i < bodies.Count; i++)
            {
                var body = bodies[i];
                var snapshot = snapshots[i];
                snapshot.Body = body;
                snapshot.Active = body.Enabled;
                snapshot.Depth = body.Depth;
                snapshot.Boxes.Clear();
                if (!body.Enabled) continue;
                var boxes = body.CurrentBoxes;
                for (int k = 0; k < boxes.Count; k++) snapshot.Boxes.Add(new PlaneBox(boxes[k], body.PlaneRect(boxes[k])));
            }
        }

        private void Probe(ChannelPair pair, Snapshot source, Snapshot target)
        {
            foreach (var sourceBox in source.Boxes)
            {
                if (!string.Equals(sourceBox.Box.Channel, pair.Source, StringComparison.Ordinal)) continue;
                foreach (var targetBox in target.Boxes)
                {
                    if (!string.Equals(targetBox.Box.Channel, pair.Target, StringComparison.Ordinal)) continue;
                    if (!sourceBox.Rect.Overlaps(targetBox.Rect)) continue;
                    var a = sourceBox.Rect;
                    var b = targetBox.Rect;
                    var overlap = Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin),
                        Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));
                    var contact = new BoxContact(source.Body, target.Body, sourceBox.Box, targetBox.Box,
                        a, b, overlap, source.Depth, target.Depth);
                    if (filter != null && !filter.Accept(in contact)) continue;
                    listener.OnContact(in contact);
                    return;
                }
            }
        }

        private void ApplyPending()
        {
            foreach (var body in pendingUnregister) bodies.Remove(body);
            pendingUnregister.Clear();
            foreach (var body in pendingRegister) bodies.Add(body);
            pendingRegister.Clear();
            for (int i = bodies.Count; i < snapshots.Count; i++)
            {
                snapshots[i].Body = null;
                snapshots[i].Boxes.Clear();
            }
        }
    }
}
