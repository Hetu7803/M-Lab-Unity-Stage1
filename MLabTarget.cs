using UnityEngine;

namespace MLab
{
    public sealed class MLabTarget : MonoBehaviour
    {
        private MLabGameManager _game;
        private MLabDrill _drill;
        private Vector3 _initialPosition;
        private float _speed;
        private float _direction;
        private float _phase;

        public void Initialize(
            MLabGameManager game,
            MLabDrill drill,
            float speed,
            float direction,
            Material bodyMaterial,
            Material helmetMaterial,
            Material chestMaterial
        )
        {
            _game = game;
            _drill = drill;
            _speed = speed;
            _direction = direction;
            _phase = Random.Range(0f, 6.28f);
            _initialPosition = transform.position;

            CreateBody(bodyMaterial, chestMaterial);
            CreateHead(helmetMaterial);
        }

        private void Update()
        {
            if (_game == null || _game.IsPaused || _game.IsFinished)
            {
                return;
            }

            if (_drill == MLabDrill.Tracking)
            {
                var movement = Mathf.Sin(Time.time * _speed + _phase)
                    * 2.3f
                    * _direction;
                transform.position = _initialPosition
                    + Vector3.right * movement;
            }
        }

        public void Hit(bool headshot)
        {
            if (_game == null || _game.IsPaused || _game.IsFinished)
            {
                return;
            }

            _game.OnTargetHit(this, headshot);
            Destroy(gameObject);
        }

        private void CreateBody(Material bodyMaterial, Material chestMaterial)
        {
            CreatePart(
                "Target torso",
                PrimitiveType.Capsule,
                new Vector3(0f, 1.05f, 0f),
                new Vector3(0.62f, 0.72f, 0.35f),
                bodyMaterial,
                true,
                false
            );
            CreatePart(
                "Target chest hitbox",
                PrimitiveType.Cube,
                new Vector3(0f, 1.10f, -0.19f),
                new Vector3(0.38f, 0.30f, 0.035f),
                chestMaterial,
                false,
                false
            );
            CreatePart(
                "Target left arm",
                PrimitiveType.Capsule,
                new Vector3(-0.39f, 1.03f, 0f),
                new Vector3(0.20f, 0.48f, 0.20f),
                bodyMaterial,
                true,
                false
            ).transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            CreatePart(
                "Target right arm",
                PrimitiveType.Capsule,
                new Vector3(0.39f, 1.03f, 0f),
                new Vector3(0.20f, 0.48f, 0.20f),
                bodyMaterial,
                true,
                false
            ).transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            CreatePart(
                "Target left leg",
                PrimitiveType.Capsule,
                new Vector3(-0.17f, 0.40f, 0f),
                new Vector3(0.23f, 0.58f, 0.24f),
                bodyMaterial,
                true,
                false
            );
            CreatePart(
                "Target right leg",
                PrimitiveType.Capsule,
                new Vector3(0.17f, 0.40f, 0f),
                new Vector3(0.23f, 0.58f, 0.24f),
                bodyMaterial,
                true,
                false
            );
        }

        private void CreateHead(Material helmetMaterial)
        {
            CreatePart(
                "Target head",
                PrimitiveType.Sphere,
                new Vector3(0f, 1.72f, -0.02f),
                new Vector3(0.38f, 0.42f, 0.38f),
                helmetMaterial,
                true,
                true
            );
        }

        private GameObject CreatePart(
            string objectName,
            PrimitiveType primitive,
            Vector3 position,
            Vector3 scale,
            Material material,
            bool hasHitbox,
            bool isHead
        )
        {
            var part = GameObject.CreatePrimitive(primitive);
            part.name = objectName;
            part.transform.SetParent(transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            if (hasHitbox)
            {
                var hitbox = part.AddComponent<MLabTargetHitbox>();
                hitbox.Initialize(this, isHead);
            }
            else
            {
                Destroy(part.GetComponent<Collider>());
            }
            return part;
        }
    }

    public sealed class MLabTargetHitbox : MonoBehaviour
    {
        private MLabTarget _target;

        public bool IsHead { get; private set; }

        public void Initialize(MLabTarget target, bool isHead)
        {
            _target = target;
            IsHead = isHead;
        }

        public void Hit()
        {
            _target.Hit(IsHead);
        }
    }
}
