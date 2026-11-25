using StickFighter;
using UnityEngine;

public sealed partial class StickmanController
{
    private void ConfigureUpperBody()
    {
        var torso = visual.Find("Torso");
        var head = visual.Find("Head");
        if (waist == null)
            waist = visual.Find("Waist");
        if (waist == null)
        {
            waist = new GameObject("Waist").transform;
            waist.SetParent(visual, false);
        }
        if (torso != null)
            torso.SetParent(waist, true);
        else
            torso = waist.Find("Torso");
        leftArm.SetParent(waist, true);
        rightArm.SetParent(waist, true);

        if (neck == null)
            neck = waist.Find("Neck");
        if (neck == null)
        {
            neck = new GameObject("Neck").transform;
            neck.SetParent(waist, false);
            neck.localPosition = new Vector3(0f, 0.85f, 0f);
        }
        if (head != null)
            head.SetParent(neck, true);
        if (neck.Find("Sprite") == null && torso != null)
        {
            var link = Instantiate(torso, neck, false);
            link.name = "Sprite";
            link.localPosition = Vector3.zero;
            link.localRotation = Quaternion.identity;
            var size = link.GetComponent<SpriteRenderer>().sprite.bounds.size;
            link.localScale = new Vector3(0.12f / size.x, 0.2f / size.y, 1f);
        }
        Debug.Assert(leftElbow.parent == leftArm && rightElbow.parent == rightArm
            && leftKnee.parent == leftLeg && rightKnee.parent == rightLeg,
            "Elbows and knees must remain attached to their upper limbs.");
    }

    private void OnValidate()
    {
        if (bodyProportions == null) bodyProportions = new FighterProportions();
        bodyProportions.Validate();
        maximumKnockoutSpeed = float.IsNaN(maximumKnockoutSpeed) || float.IsInfinity(maximumKnockoutSpeed) ? 4.8f : Mathf.Clamp(maximumKnockoutSpeed, 1f, 6f);
        maximumKnockoutLift = float.IsNaN(maximumKnockoutLift) || float.IsInfinity(maximumKnockoutLift) ? .55f : Mathf.Clamp(maximumKnockoutLift, 0f, 1f);
        knockoutGroundBraking = float.IsNaN(knockoutGroundBraking) || float.IsInfinity(knockoutGroundBraking) ? 8f : Mathf.Clamp(knockoutGroundBraking, 2f, 18f);
    }

    private void ApplyBodyProportions()
    {
        foreach (var upper in new[] { leftLeg, rightLeg, leftArm, rightArm })
        {
            bool leg = upper == leftLeg || upper == rightLeg;
            float length = leg ? Proportions.Thigh : Proportions.UpperArm;
            float lowerLength = leg ? Proportions.Shin : Proportions.Forearm;
            var lower = leg ? upper == leftLeg ? leftKnee : rightKnee : upper == leftArm ? leftElbow : rightElbow;
            upper.Find("Sprite").localPosition = new Vector3(0, -length * .5f, 0);
            lower.localPosition = new Vector3(0, -length, 0);
            lower.Find("Sprite").localPosition = new Vector3(0, -lowerLength * .5f, 0);
            upper.localRotation = lower.localRotation = Quaternion.identity;
            if (!leg) upper.localPosition = new Vector3(upper == leftArm ? -.06f : .06f, Proportions.Torso * .82f, 0);
        }
        neck.localPosition = new Vector3(0, Proportions.Torso + .02f, 0);
        var head = neck.Find("Head");
        head.localPosition = new Vector3(0, Proportions.Head * .5f, 0);
        var sprite = head.GetComponent<SpriteRenderer>().sprite;
        head.localScale = Vector3.one * (Proportions.Head / sprite.bounds.size.x);
        float bottom = bodyCollider.offset.y - bodyCollider.size.y * .5f;
        float height = Proportions.StandingHeight + Proportions.Torso + Proportions.Head + .02f + GroundOffset;
        bodyCollider.size = new Vector2(Mathf.Max(Proportions.Head + .13f, Proportions.Width * 2.5f), height);
        bodyCollider.offset = new Vector2(0, bottom + height * .5f);
    }

    private void ConfigureSkin()
    {
        var circle = neck.Find("Head").GetComponent<SpriteRenderer>().sprite;
        Debug.Assert(circle != null && circle.bounds.size.x > 0f, "Joint skin needs a valid circle sprite.");
        var texture = Texture2D.whiteTexture;
        skinSegment = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), texture.width);

        foreach (var bone in new[] { leftArm, rightArm, leftElbow, rightElbow, leftLeg, rightLeg, leftKnee, rightKnee })
        {
            var segment = bone.Find("Sprite").GetComponent<SpriteRenderer>();
            float length = -2f * segment.transform.localPosition.y;
            ResizeSkin(segment, Proportions.Width, length);
            // Rectangular segments and circular caps keep every bend the same width.
            SkinJoint(bone, "Joint", Vector2.zero, Proportions.Width, circle, segment);
            SkinJoint(bone, "Tip", new Vector2(0f, -length), Proportions.Width, circle, segment);
        }

        var torso = waist.Find("Torso").GetComponent<SpriteRenderer>();
        ResizeSkin(torso, Proportions.Width * 1.22f, Proportions.Torso);
        SkinJoint(waist, "Waist Joint", Vector2.zero, Proportions.Width * 1.22f, circle, torso);
        SkinJoint(waist, "Torso Cap", new Vector2(0f, Proportions.Torso - .035f), Proportions.Width * 1.22f, circle, torso);
        var neckSkin = neck.Find("Sprite").GetComponent<SpriteRenderer>();
        ResizeSkin(neckSkin, Proportions.Width, 0.2f);
        SkinJoint(neck, "Joint", Vector2.zero, Proportions.Width, circle, neckSkin);
    }

    private void ResizeSkin(SpriteRenderer renderer, float width, float height)
    {
        renderer.sprite = skinSegment;
        renderer.transform.localScale = new Vector3(width / skinSegment.bounds.size.x,
            height / skinSegment.bounds.size.y, 1f);
    }

    private static void SkinJoint(Transform parent, string name, Vector2 position, float diameter,
        Sprite circle, SpriteRenderer segment)
    {
        var cap = parent.Find(name);
        if (cap == null)
        {
            cap = new GameObject(name, typeof(SpriteRenderer)).transform;
            cap.SetParent(parent, false);
        }
        cap.localPosition = position;
        cap.localRotation = Quaternion.identity;
        cap.localScale = new Vector3(diameter / circle.bounds.size.x, diameter / circle.bounds.size.y, 1f);
        var renderer = cap.GetComponent<SpriteRenderer>();
        renderer.sprite = circle;
        renderer.color = segment.color;
        renderer.sharedMaterial = segment.sharedMaterial;
        renderer.sortingOrder = segment.sortingOrder;
    }

    private void ConfigureChest()
    {
        chest = new GameObject("Chest").transform;
        chest.SetParent(waist, false);
        float lowerLength = Proportions.Torso * .48f, upperLength = Proportions.Torso - lowerLength;
        chest.localPosition = new Vector3(0f, lowerLength, 0f);
        var lowerTorso = waist.Find("Torso").GetComponent<SpriteRenderer>();
        var upperTorso = Instantiate(lowerTorso, chest, false);
        upperTorso.name = "Torso";
        lowerTorso.transform.localPosition = new Vector3(0f, lowerLength * .5f, 0f);
        upperTorso.transform.localPosition = new Vector3(0f, upperLength * .5f, 0f);
        ResizeSkin(lowerTorso, Proportions.Width * 1.22f, lowerLength + .03f);
        ResizeSkin(upperTorso, Proportions.Width * 1.22f, upperLength + .03f);
        waist.Find("Torso Cap").SetParent(chest, true);
        SkinJoint(chest, "Joint", Vector2.zero, Proportions.Width * 1.22f,
            neck.Find("Head").GetComponent<SpriteRenderer>().sprite, lowerTorso);
        neck.SetParent(chest, true);
        leftArm.SetParent(chest, true);
        rightArm.SetParent(chest, true);
    }

    private Transform CreateFoot(string name, Transform knee)
    {
        var anchor = new GameObject(name).transform;
        anchor.SetParent(visual, false);
        anchor.position = knee.Find("Tip").position;
        return anchor;
    }

    private void ConfigureHands()
    {
        leftHipRest = leftLeg.localPosition;
        rightHipRest = rightLeg.localPosition;
        leftWrist = CreateHand(leftElbow);
        rightWrist = CreateHand(rightElbow);
    }

    private Transform CreateHand(Transform elbow)
    {
        var wrist = elbow.Find("Wrist");
        if (wrist != null) return wrist;
        wrist = new GameObject("Wrist").transform;
        wrist.SetParent(elbow, false);
        wrist.localPosition = elbow.Find("Tip").localPosition;
        var segment = elbow.Find("Tip").GetComponent<SpriteRenderer>();
        SkinJoint(wrist, "Hand", new Vector2(0f, -FighterProportions.HandCenterOffset), FighterProportions.HandDiameter, segment.sprite, segment);
        return wrist;
    }
}
