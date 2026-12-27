using System.Collections.Generic;
using UnityEngine;

public class headCollider : MonoBehaviour
{

    private readonly Dictionary<Collider, Vector3> contacts = new Dictionary<Collider, Vector3>();

    public bool BlocksStep(Vector3 step)
    {
        foreach (var contact in contacts)
        {
            var obstacle = contact.Key;
            if (obstacle != null && obstacle.enabled && obstacle.gameObject.activeInHierarchy &&
                Vector3.Dot(step, contact.Value) < -0.0001f)
                return true;
        }
        return false;
    }
    private static bool BlocksMovement(GameObject other)
    {
        return !other.CompareTag("floor") && !other.CompareTag("Player") &&
               !other.CompareTag("Cane") && !other.CompareTag("Left") &&
               !other.CompareTag("DoorWindow");
    }

    void OnCollisionEnter(Collision collision) => UpdateContact(collision);
    void OnCollisionStay(Collision collision) => UpdateContact(collision);

    private void UpdateContact(Collision collision)
    {
        if (!isActiveAndEnabled || !BlocksMovement(collision.gameObject) || collision.contactCount == 0)
            return;
        contacts[collision.collider] = collision.GetContact(0).normal;
    }

    void OnCollisionExit(Collision collision)
    {
        contacts.Remove(collision.collider);
    }

    void OnDisable()
    {
        contacts.Clear();
    }
}
