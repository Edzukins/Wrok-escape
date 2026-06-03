using System;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerHealth : MonoBehaviour
{
    public static event Action<float> OnHealthChanged;
    public static event Action OnDamaged;

    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float safeFallHeight = 3f;
    [SerializeField] private float damagePerExtraMeter = 15f;
    [SerializeField] private AudioClip damageSound;
    [SerializeField] private float damageSoundVolume = 0.8f;

    private CharacterController characterController;
    private AudioSource audioSource;
    private float health;
    private float highestAirY;
    private bool wasGrounded;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        health = maxHealth;
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(1f);
    }

    private void Update()
    {
        bool grounded = characterController.isGrounded;

        if (!grounded)
        {
            if (wasGrounded)
            {
                highestAirY = transform.position.y;
            }
            else
            {
                highestAirY = Mathf.Max(highestAirY, transform.position.y);
            }
        }
        else if (!wasGrounded)
        {
            ApplyFallDamage(highestAirY - transform.position.y);
        }

        wasGrounded = grounded;
    }

    private void ApplyFallDamage(float fallHeight)
    {
        float dangerousHeight = fallHeight - safeFallHeight;
        if (dangerousHeight <= 0f)
        {
            return;
        }

        TakeDamage(dangerousHeight * damagePerExtraMeter);
    }

    public void TakeDamage(float damage)
    {
        if (damage <= 0f || health <= 0f)
        {
            return;
        }

        health = Mathf.Max(0f, health - damage);
        PlayDamageSound();
        OnHealthChanged?.Invoke(health / maxHealth);
        OnDamaged?.Invoke();

        if (health <= 0f)
        {
            GameManager.Instance?.EndGame(false);
        }
    }

    private void PlayDamageSound()
    {
        if (damageSound == null || audioSource == null)
        {
            return;
        }

        audioSource.PlayOneShot(damageSound, damageSoundVolume);
    }
}
