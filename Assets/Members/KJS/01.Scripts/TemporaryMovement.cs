using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class TemporaryMovement : MonoBehaviour
{
    private Vector2 input;
    Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }
    
    private void Update()
    {
        Rotate(rb.linearVelocityX);
        rb.linearVelocity = input * 8f;
    }

    private void Rotate(float x)
    {
        if (x < 0f)
        {
            transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        }
        else 
        {
            transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        }
    }

    public void OnMove(InputValue value)
    {
        input = value.Get<Vector2>();
    }
}
