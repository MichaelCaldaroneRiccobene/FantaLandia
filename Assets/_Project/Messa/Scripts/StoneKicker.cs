using FantaLandia.Horror.Audio;
using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>Camminando contro i sassi del posteggio (corpi rigidi leggeri) li si calcia via, con il loro rumore.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class StoneKicker : MonoBehaviour
    {
        public float kick = 2.2f;
        public float maxMass = 3f;
        float lastSound;

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            Rigidbody rb = hit.rigidbody;
            if (rb == null || rb.isKinematic || rb.mass > maxMass) return;
            Vector3 dir = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
            if (dir.sqrMagnitude < 0.01f) return;
            dir.Normalize();
            float speed = GetComponent<CharacterController>().velocity.magnitude;
            rb.AddForce((dir + Vector3.up * 0.25f) * kick * Mathf.Clamp(speed, 0.6f, 3f), ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * 0.3f, ForceMode.Impulse);
            if (Time.time - lastSound > 0.25f)
            {
                lastSound = Time.time;
                HorrorAudio.PlayAt(ChurchAudio.Pebble(), hit.point, 0.35f, Random.Range(0.85f, 1.2f), 10f);
            }
        }
    }
}
