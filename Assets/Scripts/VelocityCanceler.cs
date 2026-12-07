
using UnityEngine;


public class VelocityCanceler : MonoBehaviour
{
    [System.Obsolete]
    void Update(){
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        rb.velocity = Vector2.zero;
    }
    
}
