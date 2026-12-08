using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float speed;
    public float lifeTime;    //if we want a lifetime on arrows
    public float distance;
    public int damage;

    public LayerMask whatIsSolid;

    public GameObject destroyEffectEnemy;
    public GameObject destroyEffectWall;

    private ContactFilter2D solidFilter;
    private readonly RaycastHit2D[] hitResults = new RaycastHit2D[1];

    private void Start()
    {
        //only hit non-trigger colliders on the solid layers
        solidFilter = new ContactFilter2D();
        solidFilter.SetLayerMask(whatIsSolid);
        solidFilter.useTriggers = false;

        //if we want a lifetime on arrows
        Invoke(nameof(DestroyProjectileDueToLifetime), lifeTime);
    }

    private void Update()
    {
        int hitCount = Physics2D.Raycast(transform.position, transform.up, solidFilter, hitResults, distance);

        if (hitCount > 0)
        {
            Collider2D hitCollider = hitResults[0].collider;

            if (hitCollider.CompareTag("Enemy"))
            {
                if (hitCollider.TryGetComponent<Health>(out var health))
                {
                    health.TakeDamage(damage);
                }

                DestroyProjectile(true, false);
            }
            else
            {
                DestroyProjectile(false, true);
            }

            return; //projectile is destroyed, don't move it this frame
        }

        transform.Translate(Vector2.up * speed * Time.deltaTime);
    }

    void DestroyProjectile(bool hitEnemy = false, bool hitWall = false)
    {
        if (hitEnemy)
        {
            Debug.Log("Destroying projectile; Hit Enemy");
            GameObject destroyEffectInScene = Instantiate(destroyEffectEnemy, transform.position, Quaternion.identity);
            destroyEffectInScene.GetComponent<ParticleSystem>().Play();
        }
        else if (hitWall)
        {
            Debug.Log("Destroying projectile; Hit Wall");
            GameObject destroyEffectInScene = Instantiate(destroyEffectWall, transform.position, Quaternion.identity);
            destroyEffectInScene.GetComponent<ParticleSystem>().Play();
        }
        Destroy(gameObject);
    }

    void DestroyProjectileDueToLifetime()
    {
        Debug.Log("Destroying projectile; Lifetime ran out");
        DestroyProjectile(false, false);
    }
}