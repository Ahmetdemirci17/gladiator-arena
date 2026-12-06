using System.Collections.Generic;
using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Kinematic cartoon bounce physics for detached helmets, crests, headbands, and pauldrons.
    /// Launches in an arc away from the blow, spins dramatically, bounces on the arena sand with
    /// dust puffs & metallic clanks, and comes to rest on the arena floor without colliding with
    /// CharacterControllers.
    /// </summary>
    public class FlyingGearPiece : MonoBehaviour
    {
        public static readonly List<FlyingGearPiece> ActivePieces = new List<FlyingGearPiece>();

        private Vector3 _velocity;
        private Vector3 _angularVelocity;
        private float _floorY = 0.12f;
        private float _gravity = -22f;
        private bool _isMetal = true;
        private int _bounceCount;
        private bool _settled;
        private bool _launched;

        public bool IsSettled => _settled;
        public int BounceCount => _bounceCount;

        private void OnEnable()
        {
            if (!ActivePieces.Contains(this))
                ActivePieces.Add(this);
        }

        private void OnDisable()
        {
            ActivePieces.Remove(this);
        }

        public void Launch(Vector3 velocity, Vector3 angularVelocityDeg, float restHeight = 0.14f, bool isMetal = true)
        {
            _velocity = velocity;
            _angularVelocity = angularVelocityDeg;
            _floorY = Mathf.Max(0.05f, restHeight);
            _isMetal = isMetal;
            _bounceCount = 0;
            _settled = false;
            _launched = true;
        }

        private void Update()
        {
            if (!_launched || _settled)
                return;

            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            _velocity.y += _gravity * dt;

            Vector3 pos = transform.position + _velocity * dt;
            transform.Rotate(_angularVelocity * dt, Space.World);

            // Keep tumbling gear inside the sandy arena walls
            float maxR = (ArenaGameLoop.Instance != null ? ArenaGameLoop.Instance.ArenaRadius : 15.2f) - 0.55f;
            Vector2 xz = new Vector2(pos.x, pos.z);
            if (xz.magnitude > maxR)
            {
                Vector2 normal = -xz.normalized;
                xz = xz.normalized * maxR;
                pos.x = xz.x;
                pos.z = xz.y;

                Vector3 n3 = new Vector3(normal.x, 0f, normal.y);
                _velocity = Vector3.Reflect(_velocity, n3) * 0.55f;
                _angularVelocity *= 0.7f;
            }

            // Sand floor bounce
            if (pos.y <= _floorY)
            {
                pos.y = _floorY;
                _bounceCount++;

                if (_bounceCount <= 3 && Mathf.Abs(_velocity.y) > 1.35f)
                {
                    _velocity.y = -_velocity.y * 0.44f;
                    _velocity.x *= 0.62f;
                    _velocity.z *= 0.62f;
                    _angularVelocity *= 0.64f;

                    ArenaVfx.Instance?.PlaySandPuff(new Vector3(pos.x, 0.08f, pos.z), _bounceCount == 1 ? 5 : 3);
                    if (_isMetal)
                        ArenaAudio.Instance?.PlayGearClank(pos, _bounceCount == 1 ? 0.75f : 0.40f);
                }
                else
                {
                    _velocity = Vector3.zero;
                    _angularVelocity = Vector3.zero;
                    _settled = true;
                }
            }

            transform.position = pos;
        }
    }
}
