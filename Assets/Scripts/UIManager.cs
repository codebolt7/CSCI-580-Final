using System;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    private bool _dirty = false;    // only allow regeneration when a value has been changed
    public event Action OnRegenerate;
    
    [SerializeField] private Button regenButton;
    [SerializeField] private Toggle pauseButton;
    
    [SerializeField] private Slider cloudScaleSlider;
    [SerializeField] private Slider cloudThresholdSlider;
    
    [SerializeField] private Slider rainThresholdSlider;
    [SerializeField] private Slider rainSpreadSlider;
    [SerializeField] private Slider rainPowerSlider;
    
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
        cloudThresholdSlider.onValueChanged.AddListener(ClampRainThreshold);
        
        rainThresholdSlider.onValueChanged.AddListener(MarkDirty);
        rainThresholdSlider.onValueChanged.AddListener(ClampRainThreshold);
        rainSpreadSlider.onValueChanged.AddListener(MarkDirty);
        rainPowerSlider.onValueChanged.AddListener(MarkDirty);
        
        windSpeedSlider.onValueChanged.AddListener(MarkDirty);
        
        regenButton.onClick.AddListener(() =>
            {
                if (_dirty) OnRegenerate?.Invoke();
                //_dirty = false;
            }
        );

        pauseButton.onValueChanged.AddListener(SetPause);
    }

    public float GetCloudScale()
    {
        return cloudScaleSlider.value;
    }

    public void SetCloudScale(float value)
    {
        cloudScaleSlider.value = value;
    }

    public float GetWindSpeed()
    {
        return windSpeedSlider.value;
    }

    public void SetWindSpeed(float value)
    {
        windSpeedSlider.value = value;
    }

    public float GetCloudThreshold()
    {
        return cloudThresholdSlider.value;
    }

    public void SetCloudThreshold(float value)
    {
        cloudThresholdSlider.value = value;
    }

    public float GetRainThreshold()
    {
        return rainThresholdSlider.value;
    }

    public void SetRainThreshold(float value)
    {
        rainThresholdSlider.value = value;
    }

    public float GetRainSpread()
    {
        return rainSpreadSlider.value;
    }

    public void SetRainSpread(float value)
    {
        rainSpreadSlider.value = value;
    }
    
    public float GetRainPower()
    {
        return rainPowerSlider.value;
    }

    public void SetRainPower(float value)
    {
        rainPowerSlider.value = value;
    }

    private void MarkDirty(float value)
    {
        //Debug.Log("I detect something... dirty in nature");
        _dirty = true;
    }

    private void ClampRainThreshold(float value)
    {
        rainThresholdSlider.value = Mathf.Max(rainThresholdSlider.value, cloudThresholdSlider.value);
    }

    private void SetPause(bool pause)
    {
        Time.timeScale = pause ? 0f : 1f;
    }
}
