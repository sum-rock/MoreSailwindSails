// Binds authored world-space routes once and samples only live positions and visibility on draw.
using System;
using System.Runtime.Serialization;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Ropes
{
    [DataContract]
    internal struct HardwareDefinition
    {
        [DataMember(Name = "name", IsRequired = true)]
        public string Name;

        [DataMember(Name = "parent", IsRequired = true)]
        public string Parent;
    }

    [DataContract]
    internal struct RopeDefinition
    {
        [DataMember(Name = "name", IsRequired = true)]
        public string Name;

        [DataMember(Name = "material", IsRequired = true)]
        public string Material;

        [DataMember(Name = "visibility", IsRequired = true)]
        public string Visibility;

        [DataMember(Name = "anchors", IsRequired = true)]
        public string[] Anchors;
    }

    internal sealed class BoundRope
    {
        private readonly RoutedRope rope;
        private readonly Func<Vector3>[] anchors;
        private readonly Func<bool> visible;
        private readonly Action<bool> prepare;

        internal BoundRope(
            RoutedRope rope,
            RopeDefinition definition,
            Func<string, int, Func<Vector3>> resolve,
            Func<bool> visible,
            Action<bool> prepare
        )
        {
            this.rope = rope;
            this.visible = visible;
            this.prepare = prepare;
            anchors = new Func<Vector3>[definition.Anchors.Length];
            for (int i = 0; i < anchors.Length; i++)
                anchors[i] = resolve(definition.Anchors[i], i);
        }

        internal void Draw()
        {
            bool show = visible();
            prepare?.Invoke(show);
            if (show)
                for (int i = 0; i < anchors.Length; i++)
                    rope.SetPosition(index: i, position: anchors[i]());
            rope.SetVisible(visible: show);
        }
    }
}
