using UnityEngine;

[RequireComponent(typeof(PlayerController), typeof(CapsuleCollider2D))]
public class RunDust : MonoBehaviour
{
    [SerializeField] private GameObject dustPrefab;          // try smoke_puff
    [Tooltip("Counts as 'started running' above this fraction of Max Speed. 1.1 = only when sprinting (same as the run animation).")]
    [SerializeField] private float startSpeedRatio = 1.1f;
    [Tooltip("Counts as 'stopped running' only once speed falls below this fraction of Max Speed. " +
             "Keep it well under the start ratio so small speed wobbles don't cause extra puffs.")]
    [SerializeField] private float stopSpeedRatio = 0.7f;
    [SerializeField] private float minInterval = 0.15f;      // stops spam
    [SerializeField] private float behindOffset = 0.3f;      // how far behind the feet
    [SerializeField] private float yOffset = 0f;             // nudge up or down to sit on the ground
    [SerializeField] private float size = 1f;
    [Tooltip("Tick if the smoke in your chosen effect drifts to the RIGHT as drawn.")]
    [SerializeField] private bool artDriftsRight = true;

    private PlayerController _player;
    private CapsuleCollider2D _col;
    private bool _running;
    private float _nextTime;

    private void Awake()
    {
        _player = GetComponent<PlayerController>();
        _col = GetComponent<CapsuleCollider2D>();
    }

    private void Update()
    {
        float vx = _player.Velocity.x;
        float speed = Mathf.Abs(vx);

        if (!_running)
        {
            // one puff each time a run STARTS (must be on the ground)
            if (_player.IsGrounded && speed >= _player.MaxSpeed * startSpeedRatio)
            {
                _running = true;
                if (Time.time >= _nextTime)
                {
                    Spawn(vx >= 0f ? 1 : -1);
                    _nextTime = Time.time + minInterval;
                }
            }
        }
        else if (speed < _player.MaxSpeed * stopSpeedRatio)
        {
            // only a real slow-down ends the run - jumping, landing or speed wobble doesn't
            _running = false;
        }
    }

    private void Spawn(int dir)
    {
        if (dustPrefab == null) return;

        Bounds b = _col.bounds;
        Vector3 pos = new Vector3(b.center.x - dir * behindOffset, b.min.y + yOffset, 0f);
        var go = Instantiate(dustPrefab, pos, Quaternion.identity);

        // smoke should trail behind, so it drifts opposite to the way you run
        float flip = ((dir > 0) == artDriftsRight) ? -1f : 1f;
        go.transform.localScale = new Vector3(flip * size, size, 1f);
    }
}