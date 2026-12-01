using System;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    private bool _dirty = false;    // only allow regeneration when a value has been changed
    public event Action OnRegenerate;
    
    [SerializeField] private Button regenButton;
    
    [SerializeField] private Slider cloudScaleSlider;
    [SerializeField] private Slider cloudThresholdSlider;
    [SerializeField] private Slider rainThresholdSlider;
    [SerializeField] private Slider rainSpreadSlider;
    [SerializeField] private Slider windSpeedSlider;
    
    public static UIManager Instance { get; private set; }
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        cloudScaleSlider.onValueChanged.AddListener(MarkDirty);
        cloudThresholdSlider.onValueChanged.AddListener(MarkDirty);
        rainThresholdSlider.onValueChanged.AddListener(MarkDirty);
        rainSpreadSlider.onValueChanged.AddListener(MarkDirty);
        windSpeedSlider.onValueChanged.AddListener(MarkDirty);
        
        regenButton.onClick.AddListener(() =>
            {
                if (_dirty) OnRegenerate?.Invoke();
                _dirty = false;
            }
        );
    }

    public float GetCloudScale()
    {
        return cloudScaleSlider.value;
    }

    public float GetWindSpeed()
    {
        return windSpeedSlider.value;
    }

    public float GetCloudThreshold()
    {
        return cloudThresholdSlider.value;
    }

    public float GetRainThreshold()
    {
        return rainThresholdSlider.value;
    }

    public float GetRainSpread()
    {
        return rainSpreadSlider.value;
    }

    private void MarkDirty(float value)
    {
        Debug.Log("I detect something... dirty in nature");
        _dirty = true;
    }
}
