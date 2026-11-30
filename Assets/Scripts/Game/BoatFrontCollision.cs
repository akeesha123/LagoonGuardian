using UnityEngine;

public class BoatFrontCollision : MonoBehaviour
{
    public LifeManager lifeManager;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Obstacle"))
        {
            lifeManager.LoseLife();
        }
    }
}