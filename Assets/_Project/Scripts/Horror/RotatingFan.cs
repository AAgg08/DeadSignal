using UnityEngine;

namespace DeadSignal.Horror
{
    /// <summary>
    /// Slow, creaking overhead ceiling fan / rotating alarm beacon driver.
    /// </summary>
    public class RotatingFan : MonoBehaviour
    {
        [SerializeField, Tooltip("Rotation speed in degrees per second around local axis.")]
        private float degreesPerSecond = 34f;

        [SerializeField, Tooltip("Local rotation axis.")]
        private Vector3 localAxis = Vector3.up;

        private void Update()
        {
            transform.Rotate(localAxis, degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
