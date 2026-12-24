using System;
using System.ComponentModel;
using System.Reflection;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class DesignerMetadataTests
    {
        public static void Run()
        {
            Check(typeof(Vogue3DControl), "Vogue3D", "AutoRotate", "RotationSpeed", "Supersample",
                "AdaptiveQuality", "TargetFps", "ShowFps", "CameraYaw", "CameraPitch", "CameraDistance");
            Check(typeof(VogueChart3D), "VogueChart3D", "Mode", "XAxisTitle", "YAxisTitle", "ZAxisTitle",
                "ShowGrid", "ShowLegend", "ShowTooltip", "ShowSurfaceWireframe", "GridPlaneCount",
                "BarWidth", "ScatterSize", "LineWidth");
            Check(typeof(VoguePie3D), "VoguePie3D", "DonutMode", "InnerRadiusRatio", "Thickness",
                "ShowLabels", "HoverGrow", "StartAngle");
        }

        private static void Check(Type type, string category, params string[] propertyNames)
        {
            foreach (string name in propertyNames)
            {
                PropertyInfo property = type.GetProperty(name);
                Assert.True(property != null, type.Name + "." + name + " exists");
                if (property == null)
                {
                    continue;
                }
                CategoryAttribute categoryAttribute = property.GetCustomAttribute<CategoryAttribute>();
                Assert.True(categoryAttribute != null && categoryAttribute.Category == category,
                    type.Name + "." + name + " category");
                DefaultValueAttribute defaultValue = property.GetCustomAttribute<DefaultValueAttribute>();
                Assert.True(defaultValue != null, type.Name + "." + name + " has DefaultValue");
            }
        }
    }
}
