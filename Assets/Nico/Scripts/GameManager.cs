using JetBrains.Annotations;
using System.Collections;
using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    CameraDamageEffect cameraDamageEffect;
    SoundManager soundManager;
    DamageUIController damageUIController;

    [Header("Texto de misión")]
    [SerializeField] private TMP_Text textMission;

    [SerializeField] private float letterDelay = 0.04f;

    private Coroutine missionCoroutine;

    PlayerController playerController;
    void Start()
    {
        soundManager = FindFirstObjectByType<SoundManager>();
        cameraDamageEffect = FindFirstObjectByType<CameraDamageEffect>();
        damageUIController = FindFirstObjectByType<DamageUIController>();
        playerController = FindFirstObjectByType<PlayerController>();
    }

    public void SetHealth(float health, float maxHealth)
    {
        if(cameraDamageEffect.SetHealth(health, maxHealth))
        {
            chooseDamagedUI(health, maxHealth);
        }
    }

    public void DamagePlayer()
    {
        playerController.MakeDamage();
    }

    public void OpenElevator()
    {
        soundManager.StopSound("elevator");
        soundManager.PlaySound("elevator");
    }

    public void setMission(string mission)
    {
        if (textMission == null) return;

        // Cancelar animación anterior si existe
        if (missionCoroutine != null)
            StopCoroutine(missionCoroutine);

        missionCoroutine = StartCoroutine(ChangeMission(mission));
    }

    private IEnumerator ChangeMission(string newMission)
    {
        
        if(newMission == textMission.text)
        {
            yield break; // No hacer nada si la misión es la misma
        }
        // 1. Desaparecer letra por letra
        string currentText = textMission.text;

        for (int i = currentText.Length; i >= 0; i--)
        {
            textMission.text = currentText.Substring(0, i);

            yield return new WaitForSeconds(letterDelay);
        }

        // 2. Aparecer la nueva misión letra por letra
        for (int i = 0; i <= newMission.Length; i++)
        {
            textMission.text = newMission.Substring(0, i);

            yield return new WaitForSeconds(letterDelay);
        }

        missionCoroutine = null;
    }


    public void chooseDamagedUI(float health, float maxHealth)
    {
        float healthPercentage = health / maxHealth;
        Debug.Log("Health percentage: " + healthPercentage);
        if (healthPercentage <= 0f)
        {
            damageUIController.ShowMuerto();
            //soundManager.PlaySound("death");
            soundManager.PlaySound("hit");
            soundManager.IncreaseNoiseSound();
        }
        else if (healthPercentage <= 0.3f)
        {
            damageUIController.ShowHerido();
            soundManager.PlaySound("hit");
            soundManager.IncreaseNoiseSound();
        }
        else
        {
            damageUIController.ShowGolpeado();
            soundManager.PlaySound("hit");
            soundManager.IncreaseNoiseSound();
        }
    }

    public void Walk(bool isWalking, float speed)
    {
        if (isWalking)
        {
            soundManager.StartSteps(speed);
        }
        else
        {
            soundManager.StopSteps();
        }
    }
}
