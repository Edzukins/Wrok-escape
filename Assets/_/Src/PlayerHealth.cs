using System;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerHealth : MonoBehaviour
{
    public static event Action<float> OnHealthChanged;

    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float safeFallHeight = 3f;
    [SerializeField] private float damagePerExtraMeter = 15f;

    private CharacterController characterController;
    private float health;
    private float highestAirY;
    private bool wasGrounded;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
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

        health = Mathf.Max(0f, health - dangerousHeight * damagePerExtraMeter);
        OnHealthChanged?.Invoke(health / maxHealth);

        if (health <= 0f)
        {
            GameManager.Instance?.EndGame(false);
        }
    }
}
