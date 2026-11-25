using UnityEngine;
using UnityEngine.EventSystems;

namespace StickFighter
{
    public sealed partial class MoveEditorController
    {
        private void SelectHandle(int index)
        {
            bool changed = selectedHandle != index;
            selectedHandle = index;
            for (int i = 0; i < handles.Length; i++) handles[i].GetChild(0).gameObject.SetActive(i == index);
            RefreshInspector();
            if (changed) Feedback?.Invoke("select");
        }

        private void SetTool(int value)
        {
            bool changed = tool != value;
            EndEdit();
            tool = value;
            string[] names = { "Select", "Rotate", "IK" };
            var toolbar = screen.Find("Floating Pose Tools");
            for (int i = 0; i < names.Length; i++)
                toolbar.Find("Button " + names[i]).GetComponent<UnityEngine.UI.Image>().color = i == tool
                    ? new Color32(255, 232, 59, 255) : new Color32(234, 251, 252, 255);
            if (changed) Feedback?.Invoke("select");
            hintLabel.text = value == 0 ? "Select a handle to inspect its angle." : value == 1
                ? "Rotate: drag around the parent joint. Bone lengths stay fixed."
                : "IK: drag a wrist or ankle. Unreachable targets stop at reach and joint limits.";
        }

        private void BeginHandleDrag(int index, PointerEventData data)
        {
            if (move == null) return;
            playing = false; SelectHandle(index); playTime = times[frame]; Draw(playTime);
            if (index == 6 || tool == 0) return;
            BeginEdit();
            Vector2 position = PointerPose(data);
            Vector2 origin = ParentPoint(index);
            dragStartAngle = Mathf.Atan2(position.y - origin.y, position.x - origin.x) * Mathf.Rad2Deg;
            dragStartValue = angles[(int)HandleJoints[index]];
        }

        private void DragHandle(int index, PointerEventData data)
        {
            if (!editing || index == 6 || tool == 0) return;
            Vector2 target = PointerPose(data);
            if (tool == 2 && (index == 3 || index == 5 || index == 8 || index == 10))
            {
                int side = index == 3 || index == 8 ? -1 : 1;
                bool arm = index == 3 || index == 5;
                JointId upper = arm ? (side < 0 ? JointId.LeftShoulder : JointId.RightShoulder) : (side < 0 ? JointId.LeftHip : JointId.RightHip);
                JointId lower = arm ? (side < 0 ? JointId.LeftElbow : JointId.RightElbow) : (side < 0 ? JointId.LeftKnee : JointId.RightKnee);
                Vector2 root = arm ? points[1] + MovePoseMath.Rotate(new Vector2(side * .06f, 0), angles[(int)JointId.Spine])
                    : new Vector2(side * .07f, 0);
                MovePoseMath.SolveTwoBone(root, target,
                    Vector2.down * (arm ? proportions.UpperArm : proportions.Thigh),
                    Vector2.down * (arm ? proportions.Forearm + FighterProportions.HandLength : proportions.Shin),
                    arm ? angles[(int)JointId.Spine] : 0, upper, lower, angles, proportions);
                SetAngle(upper, angles[(int)upper]); SetAngle(lower, angles[(int)lower]);
            }
            else
            {
                Vector2 origin = ParentPoint(index);
                float direction = Mathf.Atan2(target.y - origin.y, target.x - origin.x) * Mathf.Rad2Deg;
                SetAngle(HandleJoints[index], dragStartValue + Mathf.DeltaAngle(dragStartAngle, direction));
            }
            Draw(times[frame]); RefreshInspector(); RefreshFrames();
            if (tool == 2 && (index == 3 || index == 5 || index == 8 || index == 10))
            {
                ikTarget.gameObject.SetActive(true);
                ikTarget.anchoredPosition = new Vector2(421, -244) + target * 140;
                hintLabel.text = Vector2.Distance(points[index], target) > .04f
                    ? "Target limited by reach or joint angle — bone lengths stay fixed."
                    : "IK target reached · release to commit pose";
            }
        }

        private Vector2 PointerPose(PointerEventData data)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(board, data.position, data.pressEventCamera, out Vector2 local);
            return (local - new Vector2(432, -255)) / 140;
        }

        private Vector2 ParentPoint(int index)
        {
            if (index == 0) return MovePoseMath.Rotate(new Vector2(0, proportions.Torso + .02f), angles[(int)JointId.Spine]);
            if (index == 1 || index == 7 || index == 9) return Vector2.zero;
            if (index == 2 || index == 4) return points[1];
            return points[Mathf.Max(0, index - 1)];
        }

        private void SetSelectedAngle(float value)
        {
            if (move == null || selectedHandle == 6 || refreshingInspector || float.IsNaN(value) || float.IsInfinity(value)) return;
            // Slider pointer-down can change its value before the drag helper receives the same event.
            BeginEdit();
            playing = false; SetAngle(HandleJoints[selectedHandle], value); Draw(times[frame]); RefreshFrames(); RefreshInspector();
        }

        private void SetAngle(JointId joint, float value)
        {
            Vector2 limits = JointLimits.Get(joint, proportions);
            move.tracks[(int)joint].keys[frame].angle = Mathf.Clamp(value, limits.x, limits.y);
        }
    }
}
