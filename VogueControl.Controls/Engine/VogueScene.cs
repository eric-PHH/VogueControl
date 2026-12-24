using System.Collections.Generic;

namespace VogueControl
{
    public sealed class VogueScene
    {
        public List<VogueMeshInstance> Meshes { get; } = new List<VogueMeshInstance>();
        public List<VogueLine3D> Lines { get; } = new List<VogueLine3D>();
        public List<VoguePointSprite> Points { get; } = new List<VoguePointSprite>();

        public Vec3 AmbientColor = new Vec3(0.45f, 0.42f, 0.36f);
        public float AmbientIntensity = 0.55f;
        public Vec3 LightDirection = new Vec3(-0.35f, -0.85f, -0.4f).Normalize();
        public Vec3 LightColor = new Vec3(1f, 0.92f, 0.75f);
        public float LightIntensity = 0.95f;
        public Vec3 RimColor = new Vec3(1f, 0.82f, 0.35f);
        public float RimIntensity = 0.5f;

        public int FogColor = unchecked((int)0xFF141018);
        public float FogStart = 6f;
        public float FogEnd = 80f;

        public void Clear()
        {
            Meshes.Clear();
            Lines.Clear();
            Points.Clear();
        }
    }

    public sealed class VogueMeshInstance
    {
        public VogueMesh Mesh;
        public Mat4 Transform = Mat4.Identity;
        public VogueMaterial Material = new VogueMaterial();
    }

    public sealed class VogueMaterial
    {
        public int BaseColor = unchecked((int)0xFFFFFFFF);
        public float Specular = 0.12f;
        public float Shininess = 24f;
        public float Opacity = 1f;
        public bool DoubleSided;

        /// <summary>为 true 时跳过光照与高光，只保留顶点色与雾，适合热图、贴图面等需要颜色保真的对象。</summary>
        public bool Unlit;
    }

    public struct VogueLine3D
    {
        public Vec3 Start;
        public Vec3 End;
        public float WidthPixels;
        public int Color;
        public float DepthBias;
    }

    public struct VoguePointSprite
    {
        public Vec3 Position;
        public float SizePixels;
        public int Color;
        public int BorderColor;
        public float DepthBias;
    }
}
