using JetBrains.Annotations;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    CameraDamageEffect cameraDamageEffect;
    SoundManager soundManager;
    DamageUIController damageUIController;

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
