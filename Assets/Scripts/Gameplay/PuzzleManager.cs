using System;
using System.Collections;
using System.Collections.Generic;
using NutCrown.Audio;
using NutCrown.Data;
using NutCrown.Progression;
using NutCrown.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

namespace NutCrown.Gameplay
{
    /// <summary>
    /// Runs a level in 3D. Wraps the engine-free <see cref="GameSession"/> (rules, undo,
    /// completion) and keeps the nut GameObjects in sync with it, animating every change.
    /// Input arrives from <see cref="ObjectSelectionManager"/>; UI listens to the events.
    /// </summary>
    public sealed class PuzzleManager : MonoBehaviour
    {
        private static readonly Color SelectHaloColor = new Color(0.55f, 0.95f, 1f, 0.95f);
        private static readonly Color HintFromColor = new Color(1f, 0.85f, 0.2f, 1f);
        private static readonly Color HintToColor = new Color(0.35f, 1f, 0.45f, 1f);

        // Dependencies
        private MaterialLibrary _materials;
        private NutColorPalette _palette;
        private NutPool _pool;
        private EffectsManager _fx;
        private AudioManager _audio;
        private GameConfig _config;
        private CameraDirector _fitter;
        private Camera _camera;
        private MoveManager _moves;

        // Board
        private Transform _boardRoot;
        private WorkshopScene _workshop;
        private int _levelNumber;
        private readonly List<BoltController> _bolts = new List<BoltController>();
        private List<NutController>[] _stacks = new List<NutController>[0];
        private Material[] _nutMaterials;
        private Material _shaftMaterial;
        private Material _baseMaterial;
        private float _liftY;

        // Runtime state
        private int _busy;
        private bool _inputEnabled = true;
        private int _liftedBolt = -1;
        private int _dragBolt = -1;
        private Vector3 _dragPoint;
        private Move? _hint;

        public GameSession Session { get; private set; }
        public LevelData Level => Session?.Level;
        public float ElapsedSeconds { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsBusy => _busy > 0;
        public IReadOnlyList<BoltController> Bolts => _bolts;
        public Transform BoardRoot => _boardRoot;

        public event Action<int> MovesChanged;
        public event Action<TapOutcome> Tapped;
        public event Action<MoveResult> InvalidMove;
        public event Action<Move> MoveFinished;
        public event Action LevelCompleted;
        public event Action Stuck;

        public void Initialize(MaterialLibrary materials, NutColorPalette palette, NutPool pool, EffectsManager fx,
            AudioManager audio, GameConfig config, Camera cam, CameraDirector fitter)
        {
            _materials = materials;
            _workshop = new WorkshopScene(materials);
            _palette = palette;
            _pool = pool;
            _fx = fx;
            _audio = audio;
            _config = config;
            _camera = cam;
            _fitter = fitter;
            _moves = new MoveManager(config.NutMoveDuration);

            _nutMaterials = new Material[palette.Colors.Length];
            for (int i = 0; i < _nutMaterials.Length; i++)
                _nutMaterials[i] = materials.Lit(palette.Get(i), 0f, palette.NutSmoothness, "nut" + i);
            _shaftMaterial = materials.Lit(palette.BoltColor, 0.6f, 0.75f, "shaft");
            _baseMaterial = materials.Lit(palette.BoltBaseColor, 0f, 0.6f, "base");

            _boardRoot = new GameObject("Board").transform;
            _boardRoot.SetParent(transform, false);
        }

        public bool CanAcceptInput => IsRunning && _inputEnabled && _busy == 0 && Session != null && !Session.IsComplete;

        public void SetInputEnabled(bool enabled) => _inputEnabled = enabled;

        // ================================================================== Level lifecycle
        public void LoadLevel(LevelData level)
        {
            ClearBoard();
            Session = new GameSession(level);
            ElapsedSeconds = 0f;
            _levelNumber = level.LevelNumber;
            BuildBoard(level.InitialState);
            SpawnNuts(true);
            IsRunning = true;
            _inputEnabled = true;
            MovesChanged?.Invoke(0);
        }

        public void ClearBoard()
        {
            StopAllCoroutines();
            _busy = 0;
            _liftedBolt = -1;
            _dragBolt = -1;
            _hint = null;
            foreach (List<NutController> stack in _stacks)
                foreach (NutController n in stack) _pool.Release(n);
            _stacks = new List<NutController>[0];
            foreach (BoltController b in _bolts)
                if (b != null) Destroy(b.gameObject);
            _bolts.Clear();
            for (int i = _boardRoot.childCount - 1; i >= 0; i--) Destroy(_boardRoot.GetChild(i).gameObject);
            IsRunning = false;
            Session = null;
        }

        private void BuildBoard(PuzzleState state)
        {
            int count = state.BoltCount;
            Vector3[] positions = BoardLayoutCalculator.Compute(count, out float width, out float depth);

            Mesh boardMesh = ProceduralMeshes.RoundedBoard(width, depth, 0.7f, 0.35f);
            var board = new GameObject("BoardSlab");
            board.transform.SetParent(_boardRoot, false);
            board.AddComponent<MeshFilter>().sharedMesh = boardMesh;
            var mr = board.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _materials.Lit(_palette.BoardColor, 0f, 0.55f, "board");
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;

            // Carpenter's workshop around the board; its look changes with the level number.
            _workshop.Build(_boardRoot, _levelNumber, width, depth);

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Bolt");
                go.transform.SetParent(_boardRoot, false);
                go.transform.localPosition = positions[i];
                BoltController bolt = go.AddComponent<BoltController>();
                bolt.Build(i, state.Capacity, _materials, _shaftMaterial, _baseMaterial);
                _bolts.Add(bolt);
            }

            float maxTop = _bolts.Count > 0 ? _bolts[0].TopY : 1f;
            _liftY = maxTop + 0.35f;

            var bounds = new Bounds(_boardRoot.position, Vector3.zero);
            bounds.Encapsulate(_boardRoot.TransformPoint(new Vector3(-width * 0.5f, -0.35f, -depth * 0.5f)));
            bounds.Encapsulate(_boardRoot.TransformPoint(new Vector3(width * 0.5f, _liftY + 0.4f, depth * 0.5f)));
            _fitter.FitBoard(bounds);
        }

        private void SpawnNuts(bool animateIntro)
        {
            PuzzleState state = Session.State;
            _stacks = new List<NutController>[state.BoltCount];
            int order = 0;
            for (int b = 0; b < state.BoltCount; b++)
            {
                _stacks[b] = new List<NutController>();
                IReadOnlyList<int> nuts = state.GetBolt(b);
                for (int s = 0; s < nuts.Count; s++)
                {
                    NutController nut = _pool.Get(_boardRoot, _nutMaterials[nuts[s] % _nutMaterials.Length], nuts[s]);
                    Vector3 slot = LocalSlot(b, s);
                    _stacks[b].Add(nut);
                    if (animateIntro)
                    {
                        nut.Place(slot + Vector3.up * (4f + s * 0.4f));
                        StartCoroutine(DropIn(nut, slot, 0.05f + order * 0.025f));
                    }
                    else
                    {
                        nut.Place(slot);
                    }
                    order++;
                }
                _bolts[b].SetCompleted(state.IsBoltComplete(b), _materials, false);
            }
        }

        private IEnumerator DropIn(NutController nut, Vector3 slot, float delay)
        {
            _busy++;
            yield return new WaitForSeconds(delay);
            bool done = false;
            nut.MoveVertical(slot, 0.45f, 240f, () => done = true);
            while (!done) yield return null;
            nut.Bounce();
            _busy--;
        }

        private Vector3 LocalSlot(int bolt, int slot) =>
            _bolts[bolt].transform.localPosition + _bolts[bolt].SlotLocalPosition(slot);

        private Vector3 LiftedLocal(int bolt, int indexInGroup) =>
            _bolts[bolt].transform.localPosition + new Vector3(0f, _liftY + indexInGroup * BoltController.SlotPitch, 0f);

        private void Update()
        {
            if (IsRunning && Session != null && !Session.IsComplete) ElapsedSeconds += Time.deltaTime;

            if (_dragBolt >= 0 && _liftedBolt == _dragBolt)
            {
                // Lifted nuts follow the finger while dragging.
                Vector3 local = _boardRoot.InverseTransformPoint(_dragPoint);
                int group = Session.State.TopGroupSize(_dragBolt);
                List<NutController> stack = _stacks[_dragBolt];
                for (int j = 0; j < group; j++)
                {
                    NutController n = stack[stack.Count - group + j];
                    Vector3 target = new Vector3(local.x, _liftY + j * BoltController.SlotPitch, local.z);
                    n.transform.localPosition = Vector3.Lerp(n.transform.localPosition, target, 1f - Mathf.Exp(-Time.deltaTime * 22f));
                }
            }
        }

        // ================================================================== Input entry points
        public void OnBoltTapped(int bolt)
        {
            if (!CanAcceptInput) return;
            ClearHint();
            TapOutcome outcome = Session.TapBolt(bolt);
            HandleOutcome(outcome);
        }

        public void BeginDrag(int bolt)
        {
            if (!CanAcceptInput || Session.State.IsEmpty(bolt)) return;
            ClearHint();
            if (Session.SelectedBolt != bolt)
            {
                if (_liftedBolt >= 0) DropLifted();
                Session.ClearSelection();
                HandleOutcome(Session.TapBolt(bolt));
            }
            _dragBolt = bolt;
        }

        public void UpdateDrag(Vector2 screenPos)
        {
            if (_dragBolt < 0 || _camera == null) return;
            var plane = new Plane(Vector3.up, _boardRoot.TransformPoint(new Vector3(0f, _liftY, 0f)));
            Ray ray = _camera.ScreenPointToRay(screenPos);
            if (plane.Raycast(ray, out float enter)) _dragPoint = ray.GetPoint(enter);
        }

        public void EndDrag(int targetBolt)
        {
            int from = _dragBolt;
            _dragBolt = -1;
            if (from < 0 || Session == null) return;
            if (targetBolt < 0 || targetBolt == from)
            {
                // Dropped nowhere: put the nuts back on their bolt.
                Session.ClearSelection();
                DropLifted();
                return;
            }
            HandleOutcome(Session.TapBolt(targetBolt));
        }

        public bool IsDragging => _dragBolt >= 0;

        private void HandleOutcome(TapOutcome outcome)
        {
            switch (outcome.Type)
            {
                case TapOutcomeType.Selected:
                    LiftGroup(outcome.Bolt);
                    _audio?.Play(Sfx.Select);
                    Haptics.Light();
                    break;
                case TapOutcomeType.Deselected:
                    DropLifted();
                    _audio?.Play(Sfx.Drop);
                    break;
                case TapOutcomeType.Moved:
                    StartCoroutine(AnimateMove(outcome.Move, true));
                    break;
                case TapOutcomeType.Invalid:
                    DropLifted();
                    if (outcome.Bolt >= 0 && outcome.Bolt < _bolts.Count) _bolts[outcome.Bolt].Shake();
                    _audio?.Play(Sfx.Invalid);
                    Haptics.Medium();
                    InvalidMove?.Invoke(outcome.Reason);
                    break;
            }
            Tapped?.Invoke(outcome);
        }

        // ================================================================== Visual helpers
        private void LiftGroup(int bolt)
        {
            _liftedBolt = bolt;
            int group = Session.State.TopGroupSize(bolt);
            List<NutController> stack = _stacks[bolt];
            for (int j = 0; j < group; j++)
            {
                NutController n = stack[stack.Count - group + j];
                n.MoveVertical(LiftedLocal(bolt, j), 0.16f + j * 0.02f, 200f);
            }
            _bolts[bolt].ShowHalo(SelectHaloColor, true);
        }

        private void DropLifted()
        {
            if (_liftedBolt < 0) return;
            int bolt = _liftedBolt;
            _liftedBolt = -1;
            _bolts[bolt].HideHalo();
            List<NutController> stack = _stacks[bolt];
            for (int s = 0; s < stack.Count; s++)
            {
                Vector3 slot = LocalSlot(bolt, s);
                if ((stack[s].transform.localPosition - slot).sqrMagnitude > 0.0001f)
                    stack[s].MoveVertical(slot, 0.2f, -200f);
            }
        }

        private IEnumerator AnimateMove(Move move, bool fromLifted)
        {
            _busy++;
            if (_liftedBolt >= 0) _bolts[_liftedBolt].HideHalo();
            int wasLifted = _liftedBolt;
            _liftedBolt = -1;

            List<NutController> src = _stacks[move.From];
            List<NutController> dst = _stacks[move.To];
            var moving = new List<NutController>(move.Count);
            for (int k = 0; k < move.Count; k++)
            {
                NutController n = src[src.Count - 1];
                src.RemoveAt(src.Count - 1);
                moving.Add(n); // top-most first
            }
            int destStart = dst.Count;
            dst.AddRange(moving);

            // Nuts of the lifted group that did not fit drop back down.
            if (fromLifted && wasLifted == move.From)
                for (int s = 0; s < src.Count; s++)
                {
                    Vector3 slot = LocalSlot(move.From, s);
                    if ((src[s].transform.localPosition - slot).sqrMagnitude > 0.0001f) src[s].MoveVertical(slot, 0.2f, -200f);
                }

            _audio?.Play(Sfx.Move);
            int finished = 0;
            for (int k = 0; k < moving.Count; k++)
            {
                NutController n = moving[k];
                Vector3 start = n.transform.localPosition;
                Vector3 dest = LocalSlot(move.To, destStart + k);
                float travelY = Mathf.Max(start.y, _liftY + (moving.Count - 1 - k) * BoltController.SlotPitch);
                Vector3[] path = _moves.BuildPath(start, dest, travelY);
                float duration = _moves.DurationFor(path);
                float spin = _moves.SpinFor(travelY - dest.y);
                int captured = k;
                StartCoroutine(DelayedMove(n, path, duration, spin, k * 0.06f, () =>
                {
                    finished++;
                    moving[captured].Bounce();
                    if (captured == 0) _audio?.Play(Sfx.Place);
                }));
            }
            while (finished < moving.Count) yield return null;

            Haptics.Light();
            MovesChanged?.Invoke(Session.MovesUsed);
            MoveFinished?.Invoke(move);
            UpdateCompletion(move.To, true);
            UpdateCompletion(move.From, false);
            _busy--;

            if (Session.IsComplete) StartCoroutine(Celebrate());
            else if (Session.IsDeadEnd()) StartCoroutine(Tween.Delay(0.35f, () => Stuck?.Invoke()));
        }

        private IEnumerator DelayedMove(NutController n, Vector3[] path, float duration, float spin, float delay, Action done)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            bool complete = false;
            n.MovePath(path, duration, spin, () => complete = true);
            while (!complete) yield return null;
            done();
        }

        private void UpdateCompletion(int bolt, bool celebrate)
        {
            bool complete = Session.State.IsBoltComplete(bolt);
            _bolts[bolt].SetCompleted(complete, _materials, complete && celebrate);
            if (complete && celebrate)
            {
                Color c = _palette.Get(Session.State.Top(bolt));
                _fx?.Sparkle(_boardRoot.TransformPoint(LocalSlot(bolt, Session.State.Capacity - 1)), c, 18);
                _audio?.Play(Sfx.BoltComplete);
                Haptics.Medium();
            }
        }

        private IEnumerator Celebrate()
        {
            _busy++;
            IsRunning = false;
            yield return new WaitForSeconds(0.25f);
            _fx?.Confetti(_boardRoot.TransformPoint(new Vector3(0f, _liftY, 0f)));
            _audio?.Play(Sfx.Victory);
            Haptics.Success();
            for (int i = 0; i < _bolts.Count; i++)
                if (Session.State.IsBoltComplete(i)) _fx?.Sparkle(_boardRoot.TransformPoint(LocalSlot(i, Session.State.Capacity - 1)), Color.white, 10);
            yield return new WaitForSeconds(1.1f);
            _busy--;
            LevelCompleted?.Invoke();
        }

        // ================================================================== Undo / restart / hints
        public bool Undo()
        {
            if (Session == null || !IsRunning || _busy > 0) return false;
            ClearHint();
            if (_liftedBolt >= 0)
            {
                Session.ClearSelection();
                DropLifted();
            }
            if (!Session.TryUndo(out Move undone)) return false;
            _audio?.Play(Sfx.Undo);
            // Visually the undo is the reverse move.
            StartCoroutine(AnimateMoveVisualOnly(new Move(undone.To, undone.From, undone.Count)));
            return true;
        }

        private IEnumerator AnimateMoveVisualOnly(Move visual)
        {
            _busy++;
            List<NutController> src = _stacks[visual.From];
            List<NutController> dst = _stacks[visual.To];
            var moving = new List<NutController>();
            for (int k = 0; k < visual.Count; k++)
            {
                moving.Add(src[src.Count - 1]);
                src.RemoveAt(src.Count - 1);
            }
            int destStart = dst.Count;
            dst.AddRange(moving);
            int finished = 0;
            for (int k = 0; k < moving.Count; k++)
            {
                Vector3 start = moving[k].transform.localPosition;
                Vector3 dest = LocalSlot(visual.To, destStart + k);
                float travelY = _liftY + (moving.Count - 1 - k) * BoltController.SlotPitch;
                Vector3[] path = _moves.BuildPath(start, dest, travelY);
                StartCoroutine(DelayedMove(moving[k], path, _moves.DurationFor(path), _moves.SpinFor(travelY - dest.y), k * 0.05f, () => finished++));
            }
            while (finished < moving.Count) yield return null;
            UpdateCompletion(visual.From, false);
            UpdateCompletion(visual.To, false);
            MovesChanged?.Invoke(Session.MovesUsed);
            _busy--;
        }

        public void Restart()
        {
            if (Session == null) return;
            StopAllCoroutines();
            _busy = 0;
            _liftedBolt = -1;
            _dragBolt = -1;
            ClearHint();
            foreach (List<NutController> stack in _stacks)
                foreach (NutController n in stack) _pool.Release(n);
            foreach (BoltController b in _bolts)
            {
                b.HideHalo();
                b.SetCompleted(false, _materials, false);
            }
            Session.Restart();
            ElapsedSeconds = 0f;
            SpawnNuts(true);
            IsRunning = true;
            MovesChanged?.Invoke(0);
        }

        /// <summary>Rebuilds nut visuals instantly from the logical state (after bulk changes).</summary>
        public void SyncVisualsInstant()
        {
            StopAllCoroutines();
            _busy = 0;
            _liftedBolt = -1;
            _dragBolt = -1;
            foreach (List<NutController> stack in _stacks)
                foreach (NutController n in stack) _pool.Release(n);
            foreach (BoltController b in _bolts) b.HideHalo();
            SpawnNuts(false);
            IsRunning = !Session.IsComplete;
            MovesChanged?.Invoke(Session.MovesUsed);
        }

        public void ShowHint(Move move)
        {
            ClearHint();
            if (_liftedBolt >= 0)
            {
                Session.ClearSelection();
                DropLifted();
            }
            _hint = move;
            _bolts[move.From].ShowHalo(HintFromColor, true);
            _bolts[move.To].ShowHalo(HintToColor, true);
        }

        public void ClearHint()
        {
            if (_hint.HasValue)
            {
                Move m = _hint.Value;
                if (m.From < _bolts.Count) _bolts[m.From].HideHalo();
                if (m.To < _bolts.Count) _bolts[m.To].HideHalo();
            }
            _hint = null;
        }

        public Move? ActiveHint => _hint;

        // ================================================================== Picking
        /// <summary>
        /// Screen-space picking: each bolt is a vertical capsule on screen. Generous radius
        /// makes small phones comfortable without physics colliders.
        /// </summary>
        public int PickBolt(Vector2 screenPos, float toleranceScale = 1f)
        {
            if (_camera == null) return -1;
            int best = -1;
            float bestDist = float.MaxValue;
            for (int i = 0; i < _bolts.Count; i++)
            {
                Transform t = _bolts[i].transform;
                Vector3 bottom = _camera.WorldToScreenPoint(t.position);
                Vector3 top = _camera.WorldToScreenPoint(t.TransformPoint(new Vector3(0f, _bolts[i].TopY + 0.5f, 0f)));
                Vector3 side = _camera.WorldToScreenPoint(t.position + _camera.transform.right * 0.68f);
                float radius = Vector2.Distance(bottom, side) * toleranceScale;
                float d = DistanceToSegment(screenPos, bottom, top);
                if (d < radius && d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return best;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        public Vector3 BoltTopWorld(int bolt) =>
            _bolts[bolt].transform.TransformPoint(new Vector3(0f, _bolts[bolt].TopY + 0.3f, 0f));
    }
}
