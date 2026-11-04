using System;
using TMPro;
using UnityEngine;

namespace StickFighter
{
    public sealed class MoveCreationView : MonoBehaviour
    {
        private readonly UnityEngine.UI.Button[] types = new UnityEngine.UI.Button[3];
        private MoveKind selected;
        public void Initialize(Transform root, TMP_FontAsset font, Sprite shape, FighterProportions proportions,
            Action<MoveKind> create, Action back)
        {
            foreach (Transform child in root) child.gameObject.SetActive(false);
            var body = GameplayUi.Panel(root, "Create move from template", 0, 0, 1480, 780, GameplayUi.Mist, shape);
            body.anchorMin = body.anchorMax = body.pivot = new Vector2(.5f, .5f);
            body.anchoredPosition = Vector2.zero;
            GameplayUi.Text(body, "Create title", "CREATE MOVE / CHOOSE TYPE", 40, 25, 1390, 65, font, 38);
            var angles = new float[12]; var points = new Vector2[11];
            for (int i = 0; i < types.Length; i++)
            {
                int index = i; var move = MoveFactory.CreateDefault((MoveKind)i);
                types[i] = GameplayUi.Button(body, "Create " + move.kind, "", 40 + i * 470, 130, 450, 470, font, Color.white, shape);
                var drawing = new MoveEditorController.PoseDrawing(types[i].transform, "Template pose", 65,
                    new Vector2(225, -170), GameplayUi.Navy);
                for (int joint = 0; joint < angles.Length; joint++) angles[joint] = MoveEvaluator.Sample(move, (JointId)joint, move.duration * .5f);
                MovePoseMath.Evaluate(angles, points, proportions); drawing.DrawWithProfile(points, proportions);
                GameplayUi.Text(types[i].transform, "Move type", move.kind.ToString().ToUpperInvariant(), 20, 295, 410, 55, font, 32);
                GameplayUi.Text(types[i].transform, "Default move", move.name + "\n" + move.duration.ToString("0.00") + " s / 5 editable frames",
                    20, 360, 410, 85, font, 24);
                types[i].onClick.AddListener(() => Select((MoveKind)index));
            }
            GameplayUi.Text(body, "Creation hint", "Starts with a complete default move. It enters the library only after you save.", 40, 620, 1390, 50, font, 24);
            GameplayUi.Button(body, "Back from create", "CANCEL", 40, 695, 260, 60, font, Color.white, shape).onClick.AddListener(() => back());
            GameplayUi.Button(body, "Create selected type", "CREATE FROM SELECTED TEMPLATE", 790, 695, 640, 60, font, GameplayUi.Yellow, shape)
                .onClick.AddListener(() => create(selected));
            Select(MoveKind.Punch);
        }
        private void Select(MoveKind kind)
        {
            selected = kind;
            for (int i = 0; i < types.Length; i++)
                types[i].GetComponent<UnityEngine.UI.Image>().color = i == (int)kind ? GameplayUi.Yellow : Color.white;
        }
    }
}
