using System;
using UnityEngine;

namespace MLab
{
    public static class MLabMaterialFactory
    {
        private const string TemplateResourcePath = "MLab/RuntimeMaterial";

        public static Material Create(Color color, float metallic = 0f)
        {
            var template = Resources.Load<Material>(TemplateResourcePath);
            if (template == null)
            {
                throw new InvalidOperationException(
                    $"Missing required material resource: {TemplateResourcePath}."
                );
            }

            var material = new Material(template)
            {
                color = color
            };
            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", metallic);
            }
            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", 0.32f);
            }

            return material;
        }
    }
}
