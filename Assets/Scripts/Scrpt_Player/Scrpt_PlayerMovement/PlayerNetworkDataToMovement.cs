using System.Linq;
using UnityEngine;

public class PlayerNetworkDataToMovement : AbstractPlayerMovementGetter {
    void Start()
    {
        MovementInput = Vector2.zero;
        PlayerIntendedRotation = 0f;
    }

    public void SetPlayerControlValues(float xValue, float yValue, float rot) {
        MovementInput = new Vector2(xValue, yValue);
        PlayerIntendedRotation = rot;
    }

}
