using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlanetRigidbody : MonoBehaviour
{
    private Planet planet;

    public float gravity = 9.8f;
    public Vector3 velocity;

    void Start()
    {
        planet = MouseManager.instance.planets[0];
    }

    // Update is called once per frame
    void Update()
    {
        velocity -= (transform.position - planet.transform.position).normalized * gravity * TimeManager.deltaTime;

    }
    private void LateUpdate()
    {
        //Debug.Log(velocity);
        transform.position += velocity * TimeManager.deltaTime;
    }
}
