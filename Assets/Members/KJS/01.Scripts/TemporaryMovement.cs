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
        rb.linearVelocity = input * 8f;
    }
    
    public void OnMove(InputValue value)
    {
        input = value.Get<Vector2>();
    }
}
