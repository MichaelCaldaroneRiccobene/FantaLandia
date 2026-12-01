using UnityEngine;

namespace FantaLandia.Messa
{
    /// <summary>
    /// Un sasso del posteggio (si può calciare con StoneKicker). In un file suo: Unity lo vuole per poterlo attaccare
    /// agli oggetti. Quando ricade a terra forte alza un filo di polvere.
    /// </summary>
    public class Pebble : MonoBehaviour
    {
        float next;

        void OnCollisionEnter(Collision c)
        {
            if (Time.time < next || c.relativeVelocity.magnitude < 1.8f || c.contactCount == 0) return;
            next = Time.time + 0.25f;
            MessaFx.Dust(c.GetContact(0).point, new Color(0.7f, 0.66f, 0.6f, 0.4f), 3, 0.35f, 0.16f, 0.9f);
        }
    }
}
