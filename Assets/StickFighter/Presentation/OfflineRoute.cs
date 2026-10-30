using UnityEngine;

namespace StickFighter
{
    public sealed class OfflineRoute : MonoBehaviour
    {
        [SerializeField] private string destination;
        public string Destination => destination;
        public void Configure(string value) { destination = value; }
    }
}
