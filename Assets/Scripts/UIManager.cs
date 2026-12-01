using System;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    private bool _dirty = false;    // only allow regeneration when a value has been changed
    public event Action OnRegenerate;
    
    [SerializeField] private Button regenButton;
    [SerializeField] private Slider cloudThresholdSlider;
    [SerializeField] private Slider rainThresholdSlider;
    [SerializeField] private InputField windSpeedXInput;
    [SerializeField] private InputField windSpeedZInput;
    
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
        regenButton.onClick.AddListener(() =>
            {
                if (_dirty) OnRegenerate?.Invoke();
                _dirty = false;
            }
        );
    }

    public Vector3 GetWindSpeed()
    {
        if (!float.TryParse(windSpeedXInput.text, out float windX)) return Vector3.zero;
        if (!float.TryParse(windSpeedZInput.text, out float windZ)) return Vector3.zero;
        return new(windX, 0f, windZ);
    }

    public float GetCloudThreshold()
    {
        return cloudThresholdSlider.value;
    }

    public float GetRainThreshold()
    {
        return  rainThresholdSlider.value;
    }
}
