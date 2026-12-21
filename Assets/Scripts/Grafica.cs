using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public static class Grafica
{
    public static Fog niebla;
    public static ColorAdjustments ajustes;
    public static Exposure exposicion;
    public static VolumetricClouds nubes;

    public static void PrepararCamara(Camera cam)
    {
        HDAdditionalCameraData datos = cam.GetComponent<HDAdditionalCameraData>();
        if (datos == null)
        {
            datos = cam.gameObject.AddComponent<HDAdditionalCameraData>();
        }
        datos.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
        datos.customRenderingSettings = true;
        datos.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.Water] = true;
        datos.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.Water, true);
        datos.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.VolumetricClouds] = true;
        datos.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.VolumetricClouds, true);
        datos.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.Volumetrics] = true;
        datos.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.Volumetrics, true);
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 4000f;
    }

    public static void CrearVolumen()
    {
        GameObject g = new GameObject("Volumen");
        Volume v = g.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 10;
        VolumeProfile perfil = ScriptableObject.CreateInstance<VolumeProfile>();

        VisualEnvironment entorno = perfil.Add<VisualEnvironment>(true);
        entorno.skyType.Override((int)SkyType.PhysicallyBased);
        entorno.skyAmbientMode.Override(SkyAmbientMode.Dynamic);

        PhysicallyBasedSky cielo = perfil.Add<PhysicallyBasedSky>(true);
        cielo.groundTint.Override(new Color(0.2f, 0.28f, 0.32f));

        nubes = perfil.Add<VolumetricClouds>(true);
        nubes.enable.Override(true);
        nubes.cloudPreset = VolumetricClouds.CloudPresets.Sparse;

        niebla = perfil.Add<Fog>(true);
        niebla.enabled.Override(true);
        niebla.enableVolumetricFog.Override(true);
        niebla.meanFreePath.Override(600f);
        niebla.baseHeight.Override(0f);
        niebla.maximumHeight.Override(120f);
        niebla.albedo.Override(new Color(0.9f, 0.93f, 1f));
        niebla.depthExtent.Override(160f);

        exposicion = perfil.Add<Exposure>(true);
        exposicion.mode.Override(ExposureMode.AutomaticHistogram);
        exposicion.limitMin.Override(-1f);
        exposicion.limitMax.Override(15f);
        exposicion.compensation.Override(0.4f);
        exposicion.adaptationSpeedDarkToLight.Override(2f);
        exposicion.adaptationSpeedLightToDark.Override(1.2f);

        Tonemapping tono = perfil.Add<Tonemapping>(true);
        tono.mode.Override(TonemappingMode.ACES);

        Bloom bloom = perfil.Add<Bloom>(true);
        bloom.intensity.Override(0.25f);
        bloom.scatter.Override(0.65f);

        ajustes = perfil.Add<ColorAdjustments>(true);
        ajustes.contrast.Override(8f);
        ajustes.saturation.Override(6f);
        ajustes.colorFilter.Override(Color.white);

        Vignette vineta = perfil.Add<Vignette>(true);
        vineta.intensity.Override(0.22f);
        vineta.smoothness.Override(0.5f);

        ScreenSpaceAmbientOcclusion ao = perfil.Add<ScreenSpaceAmbientOcclusion>(true);
        ao.intensity.Override(1.2f);
        ao.radius.Override(1.5f);

        ScreenSpaceReflection reflejos = perfil.Add<ScreenSpaceReflection>(true);
        reflejos.enabled.Override(true);

        GlobalIllumination gi = perfil.Add<GlobalIllumination>(true);
        gi.enable.Override(true);

        ContactShadows contacto = perfil.Add<ContactShadows>(true);
        contacto.enable.Override(true);
        contacto.length.Override(0.4f);

        HDShadowSettings sombras = perfil.Add<HDShadowSettings>(true);
        sombras.maxShadowDistance.Override(300f);

        v.sharedProfile = perfil;
    }

    public static void Puntual(Light l, float candelas)
    {
        if (l.GetComponent<HDAdditionalLightData>() == null)
        {
            l.gameObject.AddComponent<HDAdditionalLightData>();
        }
        l.lightUnit = LightUnit.Candela;
        l.intensity = candelas;
    }

    public static void Direccional(Light l, float lux)
    {
        if (l.GetComponent<HDAdditionalLightData>() == null)
        {
            l.gameObject.AddComponent<HDAdditionalLightData>();
        }
        l.lightUnit = LightUnit.Lux;
        l.intensity = lux;
    }
}
