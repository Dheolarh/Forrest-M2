using System;
using LeTai.TrueShadow;
using LeTai.TrueShadow.PluginInterfaces;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(MPUIKIT.MPImage), typeof(TrueShadow))]
public sealed class MpImageTrueShadowCaster : MonoBehaviour, ITrueShadowCasterMaterialProvider
{
    private MPUIKIT.MPImage _image;
    private TrueShadow _shadow;

    public event Action materialReplaced;
    public event Action materialModified;

    private void OnEnable()
    {
        TryGetComponent(out _image);
        TryGetComponent(out _shadow);
        if (_image != null) _image.RegisterDirtyMaterialCallback(OnMaterialModified);
        if (_shadow != null) _shadow.RefreshPlugins();
        materialReplaced?.Invoke();
    }

    private void OnDisable()
    {
        if (_image != null) _image.UnregisterDirtyMaterialCallback(OnMaterialModified);
        if (_shadow != null) _shadow.RefreshPlugins();
    }

    public Material GetTrueShadowCasterMaterial() => _image != null ? _image.materialForRendering : null;

    private void OnMaterialModified() => materialModified?.Invoke();
}
