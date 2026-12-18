using System;
using System.Collections.Generic;
using DG.Tweening;
using SignQuest.Audio;
using SignQuest.UI;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SignQuest.Game
{
    /// <summary>
    /// The chest opening in the world (spec 2026-12-18 reward FX §5.3): the camera closes in, the chest shakes, the lid
    /// opens frame by frame with Epic Toon FX bursts, and coins / gems / stars jump out into a pile around it. The pile
    /// pieces go into <paramref name="pile"/> for the reward flight, which waits (<see cref="RewardFx.Hold"/>) until the
    /// scene is over. Movement is locked meanwhile.
    /// </summary>
    public static class ChestOpening
    {
        /// <summary>Plays the scene; <paramref name="done"/> runs exactly once, also when it is cut short.</summary>
        public static void Play(SpriteRenderer chest, IReadOnlyList<Sprite> frames, int exp, int coins, List<RewardPiece> pile, Action done)
        {
            if (chest == null || frames == null || frames.Count < ChestArt.Frames)
            {
                done?.Invoke();
                return;
            }
            var lib = SignFxLibrary.Load();
            var L = lib != null && lib.Layout != null ? lib.Layout : new SignFxLayout();
            var world = CombatStage.World;
            object owner = chest;
            var tr = chest.transform;
            var baseScale = tr.localScale;
            var basePos = tr.position;
            var center = chest.bounds.center;
            var last = frames[ChestArt.Frames - 1];
            bool released = false, finished = false;

            RewardFx.Hold(owner);
            GameplayInput.SetBlocked(owner, true);

            void ReleaseCamera()
            {
                if (released) return;
                released = true;
                world?.Release(L.ChestRelease);
            }

            void Finish()
            {
                if (finished) return;
                finished = true;
                GameplayInput.SetBlocked(owner, false);
                RewardFx.Release(owner);
                ReleaseCamera();
                if (chest != null)
                {
                    chest.sprite = last;
                    tr.localScale = baseScale;
                    tr.position = basePos;
                }
                done?.Invoke();
            }

            var seq = DOTween.Sequence().SetUpdate(true).SetLink(chest.gameObject);
            seq.AppendCallback(() => world?.Focus(center, L.ChestZoom, L.ChestFocus));
            seq.AppendInterval(L.ChestFocus);
            seq.AppendCallback(() => world?.Spawn("chest.rays", center));
            seq.Append(tr.DOShakePosition(L.ChestShake, new Vector3(baseScale.x * 0.12f, 0f, 0f), 12, 0f, false, true));
            for (int f = 1; f < ChestArt.Frames; f++)
            {
                var frame = frames[f];
                bool first = f == 1;
                seq.AppendCallback(() =>
                {
                    chest.sprite = frame;
                    if (first) Sound.Play(SoundKeys.WorldChest);
                });
                seq.AppendInterval(L.ChestFrame);
            }
            seq.AppendCallback(() =>
            {
                world?.Spawn("chest.unbox", center);
                world?.Spawn("chest.coins", center);
                Sound.Play(SoundKeys.ChestBurst);
                SpawnPile(chest, lib, L, exp, coins, pile);
            });
            seq.Append(tr.DOPunchScale(new Vector3(baseScale.x * 0.25f, -baseScale.y * 0.2f, 0f), 0.3f, 6));
            seq.AppendInterval(Mathf.Max(0f, L.PileJump - 0.3f));
            seq.AppendCallback(() => world?.Spawn("chest.sparkle", PileCenter(chest, L)));
            seq.AppendInterval(L.PileSparkle);
            seq.AppendCallback(ReleaseCamera);
            seq.AppendInterval(L.ChestRelease);
            seq.OnComplete(Finish);
            seq.OnKill(Finish);
        }

        private static Vector3 PileCenter(SpriteRenderer chest, SignFxLayout L) =>
            chest == null ? Vector3.zero : chest.bounds.center + Vector3.down * chest.bounds.extents.y * 0.7f;

        /// <summary>Coins, gems and stars jump out of the chest and land in a pile at its feet.</summary>
        private static void SpawnPile(SpriteRenderer chest, SignFxLibrary lib, SignFxLayout L, int exp, int coins, List<RewardPiece> pile)
        {
            if (chest == null || lib == null || pile == null) return;
            var pieces = new List<RewardPiece>();
            foreach (int v in RewardSplit.Values(coins, RewardSplit.CoinPieces(coins, L.CoinPiecesMin, L.CoinPiecesMax)))
                pieces.Add(new RewardPiece { Kind = RewardPieceKind.Coin, Value = v, Sprite = lib.Coin });
            var exps = RewardSplit.Values(exp, RewardSplit.ExpPieces(exp, L.ExpPerPiece, L.ExpPiecesMin, L.ExpPiecesMax));
            for (int i = 0; i < exps.Length; i++)
            {
                bool gem = i % 2 == 0 && lib.Gems != null && lib.Gems.Length > 0;
                var sprite = gem ? lib.Gems[Random.Range(0, lib.Gems.Length)] : lib.Star;
                pieces.Add(new RewardPiece { Kind = RewardPieceKind.Exp, Value = exps[i], Sprite = sprite != null ? sprite : lib.Star });
            }

            var from = chest.bounds.center + Vector3.up * chest.bounds.extents.y * 0.3f;
            var feet = PileCenter(chest, L);
            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                if (p.Sprite == null) continue;
                var sr = new GameObject(p.Kind == RewardPieceKind.Coin ? "PileCoin" : "PileExp").AddComponent<SpriteRenderer>();
                sr.sprite = p.Sprite;
                sr.color = p.Kind == RewardPieceKind.Exp && p.Sprite == lib.Star ? lib.Visuals.ExpTint : Color.white;
                sr.sortingLayerID = chest.sortingLayerID;
                sr.sortingOrder = chest.sortingOrder + 1 + i;
                var t = sr.transform;
                t.position = from;
                float size = Mathf.Max(0.01f, p.Sprite.bounds.size.x);
                t.localScale = Vector3.one * (L.PileWorldSize / size);
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float radius = Mathf.Sqrt(Random.value) * L.PileRadius;
                var land = feet + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.35f, 0f);
                t.DOJump(land, Random.Range(0.6f, 1.1f), 1, L.PileJump * Random.Range(0.8f, 1f))
                    .SetDelay(i * 0.02f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(sr.gameObject);
                t.DORotate(new Vector3(0f, 0f, Random.Range(-40f, 40f)), L.PileJump).SetUpdate(true).SetLink(sr.gameObject);
                p.World = t;
                pile.Add(p);
            }
        }
    }
}
