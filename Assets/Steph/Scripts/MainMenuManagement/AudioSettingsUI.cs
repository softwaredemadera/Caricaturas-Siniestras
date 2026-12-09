using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class AudioSettingsUI : MonoBehaviour
{
    [Header("Referencia")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private Slider generalSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider effectsSlider;

    // Claves con las que PlayerPrefs guarda cada valor.
    private const string GeneralKey = "VolumeGeneral";
    private const string MusicKey = "VolumeMusic";
    private const string EffectsKey = "VolumeEffects";

    private void Start()
    {
        // Recupera los valores guardados
        // Si todavía no hay valores, empieza en 1, es decir, volumen completo
        float general = PlayerPrefs.GetFloat(GeneralKey, 1f);
        float music = PlayerPrefs.GetFloat(MusicKey, 1f);
        float effects = PlayerPrefs.GetFloat(EffectsKey, 1f);


        // Muestra esos valores en los sliders sin activar sus eventos para que no intente guardar otra vez
        generalSlider.SetValueWithoutNotify(general);
        musicSlider.SetValueWithoutNotify(music);
        effectsSlider.SetValueWithoutNotify(effects);

        // Aplica los valores recuperados al AudioMixer
        SetMixerVolume("MasterVolume", general);
        SetMixerVolume("MusicVolume", music);
        SetMixerVolume("EffectsVolume", effects);
    }

    // Este método se conecta al slider General desde On Value Changed
    public void SetGeneral(float value)
    {
        // Ajusta el volumen maestro del mixer
        SetMixerVolume("MasterVolume", value);
        // Guarda el valor para conservarlo entre escenas y sesiones
        PlayerPrefs.SetFloat(GeneralKey, value);
    }

    // Este método se conecta al slider Música
    public void SetMusic(float value)
    {
        SetMixerVolume("MusicVolume", value);
        PlayerPrefs.SetFloat(MusicKey, value);
    }

    // Este método se conecta al slider Efectos
    public void SetEffects(float value)
    {
        SetMixerVolume("EffectsVolume", value);
        PlayerPrefs.SetFloat(EffectsKey, value);
    }

    // Convierte el valor lineal del slider (0 a 1) a decibelios,
    // que es la unidad que utiliza el control de volumen del AudioMixer
    private void SetMixerVolume(string parameterName, float value)
    {
        // El valor 0 no se puede convertir con Log10
        // Por eso lo tratamos como silencio (-80 dB)
        float decibels = value <= 0.0001f ? -80f : Mathf.Log10(value) * 20f;

        // Busca el parámetro expuesto con ese nombre (en exposed parameters) y cambia su valor
        mixer.SetFloat(parameterName, decibels);
    }

    private void OnDisable()
    {
        // Escribe en disco los valores modificados de PlayerPrefs
        // cuando este objeto se desactiva al salir del panel
        PlayerPrefs.Save();
    }
}
