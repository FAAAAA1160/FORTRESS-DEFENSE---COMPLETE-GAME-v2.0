using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ArrowProjectile : Projectile, IListener, ICanTakeDamage
{
    public SpriteRenderer arrowImage;
    Sprite originalSprite;
    Vector3 originalScale;
    Vector2 oldPos;
     int Damage = 30;
    public GameObject DestroyEffect;
    public int pointToGivePlayer;
    public float timeToLive = 3;
    public AudioClip soundHitEnemy;
    [Range(0, 1)]
    public float soundHitEnemyVolume = 0.5f;
    public AudioClip soundHitNothing;
    [Range(0, 1)]
    public float soundHitNothingVolume = 0.5f;

    public GameObject ExplosionObj;
    float timeToLiveCounter = 0;
    public bool parentToHitObject = true;

    bool isHit = false;
    Rigidbody2D rig;
    bool criticalDamage = false;
    WeaponEffect arrowEffect;
    float disableAtYPos = -1;
    WEAPON_EFFECT forceEffect;
    
    void Awake()
    {
        if (arrowImage != null)
            originalSprite = arrowImage.sprite;
        originalScale = transform.localScale;
    }
    
    void OnEnable()
    {
        StopAllCoroutines();  // 停止所有协程，防止竞态条件
        timeToLiveCounter = timeToLive;
        isHit = false;
        disableAtYPos = -1;
        oldPos = transform.position;
        
        if (arrowImage != null && originalSprite != null)
            arrowImage.sprite = originalSprite;
        transform.localScale = originalScale;

        if (rig == null)
            rig = GetComponent<Rigidbody2D>();
        rig.isKinematic = false;
    }

    public void Init(int damageMin, int damageMax, Vector2 velocityForce, float gravityScale, bool isCritical, WeaponEffect _arrowEffect, WEAPON_EFFECT _forceEffect = WEAPON_EFFECT.NONE, float _disableAtYPos = - 1)
    {
        StopAllCoroutines();  // 停止所有协程，防止竞态条件
        isHit = false;
        timeToLiveCounter = timeToLive;
        oldPos = transform.position;
        
        if (arrowImage != null && originalSprite != null)
            arrowImage.sprite = originalSprite;
        transform.localScale = originalScale;
        
        arrowEffect = _arrowEffect;
        forceEffect = _forceEffect;
        Damage = Random.Range(damageMin, damageMax);
        criticalDamage = isCritical;
        rig = GetComponent<Rigidbody2D>();
        rig.gravityScale = gravityScale;
        rig.linearVelocity = velocityForce;
        rig.isKinematic = false;
        disableAtYPos = _disableAtYPos;
        
        transform.parent = null;
    }

    void Start()
    {
        oldPos = transform.position;

        GameManager.Instance.listeners.Add(this);
    }

    public Vector2 checkTargetDistanceOffset = new Vector2(-0.25f,0);
    public float checkTargetDistance = 1;

    // Update is called once per frame
    void Update()
    {
        if (isHit)
            return;

        if ((Vector2)transform.position != oldPos)
        {
            transform.right = ((Vector2)transform.position - oldPos).normalized;
        }

        //check hit target
        RaycastHit2D hit = Physics2D.Linecast(oldPos, transform.position, LayerCollision);
        if (hit)
        {
            Hit(hit);
            isHit = true;
        }

        oldPos = transform.position;

        if ((timeToLiveCounter -= Time.deltaTime) <= 0)
        {
            DestroyProjectile();
        }

        if(disableAtYPos != -1)
        {
            if (transform.position.y < disableAtYPos)
            {
                SoundManager.PlaySfx(soundHitNothing, soundHitNothingVolume);
                StartCoroutine(DestroyProjectile(0));  // 立即消失
                isHit = true;
            }
        }
        //check hit
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine((Vector2)transform.position + checkTargetDistanceOffset, (Vector2)transform.position + checkTargetDistanceOffset + (Vector2)transform.right * checkTargetDistance);
    }

    public override void OnTriggerEnter2D(Collider2D other)
    {
 
    }

    void Hit(RaycastHit2D other)
    {
        transform.position = other.point + (Vector2)(transform.position - transform.Find("head").position);
        
        var takeDamage = (ICanTakeDamage)other.collider.gameObject.GetComponent(typeof(ICanTakeDamage));
        if (takeDamage != null)
        {
            OnCollideTakeDamage(other.collider, takeDamage);
            if (criticalDamage)
                FloatingTextManager.Instance.ShowText("CRIT!", Vector2.up, Color.yellow, other.collider.gameObject.transform.position, 30);

        }
        else
            OnCollideOther(other.collider);
        //}
    }

    IEnumerator DestroyProjectile(float delay = 0)
    {
        var rig = GetComponent<Rigidbody2D>();
        rig.linearVelocity = Vector2.zero;
        rig.isKinematic = true;

        yield return new WaitForSeconds(delay);
        if (DestroyEffect != null)
            SpawnSystemHelper.GetNextObject(DestroyEffect, true).transform.position = transform.position;

        if (Explosion)
        {
            var bullet = Instantiate(ExplosionObj, transform.position, Quaternion.identity) as GameObject;
        }

        gameObject.SetActive(false);
    }

    public void TakeDamage(float damage, Vector2 force, Vector2 hitPoint, GameObject instigator, BODYPART bodyPart = BODYPART.NONE)
    {
        SoundManager.PlaySfx(soundHitNothing, soundHitNothingVolume);
        StartCoroutine(DestroyProjectile(0));  // 立即消失
    }

    protected override void OnCollideOther(Collider2D other)
    {
        SoundManager.PlaySfx(soundHitNothing, soundHitNothingVolume);
        
        // AOE类型命中任何东西都会爆炸
        if (arrowEffect != null && arrowEffect.effectType == WEAPON_EFFECT.AOE)
        {
            ApplyAoeDamage(transform.position, Damage);
        }
        
        StartCoroutine(DestroyProjectile(0));
        if (parentToHitObject)
            transform.parent = other.gameObject.transform;
    }

    protected override void OnCollideTakeDamage(Collider2D other, ICanTakeDamage takedamage)
    {
        base.OnCollideTakeDamage(other, takedamage);

        takedamage.TakeDamage(Damage, Vector2.zero, transform.position, Owner,BODYPART.NONE, arrowEffect, forceEffect);
        SoundManager.PlaySfx(soundHitEnemy, soundHitEnemyVolume);
        
        if (arrowEffect != null && arrowEffect.effectType == WEAPON_EFFECT.AOE)
        {
            ApplyAoeDamage(transform.position, Damage);
        }

        StartCoroutine(DestroyProjectile(0));

        if (parentToHitObject)
            transform.parent = other.gameObject.transform;
    }

    void ApplyAoeDamage(Vector2 hitPoint, int damage)
    {
        // 生成AOE特效
        if (arrowEffect.aoeEffectPrefab != null)
        {
            GameObject aoeEffect = Instantiate(arrowEffect.aoeEffectPrefab, hitPoint, Quaternion.identity);
            Destroy(aoeEffect, 2f);
        }

        // 获取范围内的所有敌人
        Collider2D[] hits = Physics2D.OverlapCircleAll(hitPoint, arrowEffect.aoeRadius, LayerCollision);
        
        foreach (var hit in hits)
        {
            if (hit.gameObject == gameObject) continue;
            
            var targetDamage = hit.gameObject.GetComponent<ICanTakeDamage>();
            if (targetDamage != null && hit.gameObject != Owner)
            {
                targetDamage.TakeDamage(damage, Vector2.zero, hitPoint, Owner, BODYPART.NONE, null, WEAPON_EFFECT.NONE);
            }
        }
    }

    protected override void OnCollideTakeDamageBodyPart(Collider2D other, ICanTakeDamageBodyPart takedamage)
    {
        base.OnCollideTakeDamageBodyPart(other, takedamage);
        WeaponEffect weaponEffect = new WeaponEffect();
        takedamage.TakeDamage(Damage, force, transform.position, Owner);
        
        // AOE类型命中任何东西都会爆炸
        if (arrowEffect != null && arrowEffect.effectType == WEAPON_EFFECT.AOE)
        {
            ApplyAoeDamage(transform.position, Damage);
        }
        
        StartCoroutine(DestroyProjectile(0));

        if (parentToHitObject)
            transform.parent = other.gameObject.transform;
    }

    bool isStop = false;
    #region IListener implementation

    public void IPlay()
    {
        //		throw new System.NotImplementedException ();
    }

    public void ISuccess()
    {
        //		throw new System.NotImplementedException ();
    }

    public void IPause()
    {
        //		throw new System.NotImplementedException ();
    }

    public void IUnPause()
    {
        //		throw new System.NotImplementedException ();
    }

    public void IGameOver()
    {
        //		throw new System.NotImplementedException ();
    }

    public void IOnRespawn()
    {
        //		throw new System.NotImplementedException ();
    }

    public void IOnStopMovingOn()
    {
        //		Debug.Log ("IOnStopMovingOn");
        //		anim.enabled = false;
        isStop = true;
        //		GetComponent<Rigidbody2D> ().isKinematic = true;
    }

    public void IOnStopMovingOff()
    {
        //		anim.enabled = true;
        isStop = false;
        //		GetComponent<Rigidbody2D> ().isKinematic = false;
    }

    public void TakeDamage(float damage, Vector2 force, Vector2 hitPoint, GameObject instigator, BODYPART bodyPart = BODYPART.NONE, WeaponEffect weaponEffect = null, WEAPON_EFFECT forceEffect = WEAPON_EFFECT.NONE)
    {
        StartCoroutine(DestroyProjectile(0));
    }

    #endregion
}
