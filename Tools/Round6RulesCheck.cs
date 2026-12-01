using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using StickFighter;
using UnityEngine;

// A serializer substitute only for this external filesystem/rule check.
// It is not compiled into Assets or used by the game.
namespace UnityEngine
{
    public static class JsonUtility
    {
        public static string ToJson(object value, bool pretty = false) => JsonSerializer.Serialize(value, value.GetType(),
            new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true, WriteIndented = pretty });
        public static T FromJson<T>(string json)
        {
            try { using (var document = JsonDocument.Parse(json)) return (T)Read(typeof(T), document.RootElement); }
            catch (Exception error) when (error is JsonException || error is InvalidOperationException || error is FormatException)
            { throw new ArgumentException("Invalid JSON", error); }
        }
        private static object Read(Type type, JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.Null) return null;
            if (type == typeof(string)) return value.GetString();
            if (type == typeof(int)) return value.GetInt32();
            if (type == typeof(float)) return value.GetSingle();
            if (type == typeof(bool)) return value.GetBoolean();
            if (type.IsEnum) return Enum.ToObject(type, value.GetInt32());
            if (type.IsArray)
            {
                var result = Array.CreateInstance(type.GetElementType(), value.GetArrayLength());
                int i = 0; foreach (var item in value.EnumerateArray()) result.SetValue(Read(type.GetElementType(), item), i++);
                return result;
            }
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                var list = (IList)Activator.CreateInstance(type);
                foreach (var item in value.EnumerateArray()) list.Add(Read(type.GetGenericArguments()[0], item));
                return list;
            }
            var instance = Activator.CreateInstance(type, true);
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public))
                if (value.TryGetProperty(field.Name, out var member)) field.SetValue(instance, Read(field.FieldType, member));
            return instance;
        }
    }
}

public static class Round6RulesCheck
{
    private static int checks;
    private static void Require(bool condition, string message)
    { checks++; if (!condition) throw new InvalidOperationException(message); }
    private static MoveDefinition Frames(int count)
    {
        var move = MoveFactory.Guard();
        foreach (var track in move.tracks)
        {
            track.keys.Clear();
            for (int i = 0; i < count; i++) track.keys.Add(new PoseKey { time = move.duration * i / (count - 1) });
        }
        return move;
    }
    public static string Run(string directory)
    {
        var punch = AttackProfile.For(MoveKind.Punch);
        var kick = AttackProfile.For(MoveKind.Kick);
        int head = punch.DamageAt(HurtRegion.Head, 8f), body = punch.DamageAt(HurtRegion.Body, 8f);
        int arms = punch.DamageAt(HurtRegion.Arms, 8f), legs = punch.DamageAt(HurtRegion.Legs, 8f);
        Require(head > body && body > legs && legs > arms, "Unguarded hits need four distinct region strengths");
        Require(punch.DamageAt(HurtRegion.Body, 14f) >= punch.DamageAt(HurtRegion.Body, 2f) + 5,
            "Fast and slow punches have insufficient damage separation");
        Require(kick.DamageAt(HurtRegion.Body, 8f) >= body + 9, "Punch and kick are too close at the same impact speed");
        Require(kick.DamageAt(HurtRegion.Head, 1000f) == kick.DamageAt(HurtRegion.Head, 15f),
            "Impact speed needs a ceiling");
        Require(GuardRules.Damage(head, true, HurtRegion.Head, null) == head, "Guard must not reduce head hits");
        Require(GuardRules.Damage(body, true, HurtRegion.Body, null) < body, "Guard must still reduce body hits");

        var strikes = new LimbStrikeContacts();
        var extended = new Vector2(1f, 0f);
        Require(strikes.Resolve(7, 0, true, extended, .12f, 6f, true), "First hand should hit");
        Require(!strikes.Resolve(7, 0, true, extended, .24f, 6f, true), "Continuous touch duplicated damage");
        Require(!strikes.Resolve(7, 1, true, extended, .24f, 0f, true), "Passive second hand should not spend its strike");
        Require(strikes.Resolve(7, 1, true, extended, .25f, 7f, true), "First hand incorrectly blocked second hand");
        Require(!strikes.Resolve(7, 0, false, extended, .3f, 0f, true), "Gap caused by target movement must not deal damage");
        Require(!strikes.Resolve(7, 0, true, extended, .4f, 6f, true), "Target movement alone rearmed the hand");
        Require(!strikes.Resolve(7, 0, false, Vector2.zero, .5f, 6f, true), "Withdrawal must not deal damage");
        Require(strikes.Resolve(7, 0, true, extended, .6f, 6f, true), "A renewed strike after withdrawal should hit");
        strikes.Resolve(7, 0, false, Vector2.zero, .7f, 6f, true);
        Require(strikes.Resolve(7, 0, true, extended, .8f, 6f, true), "Third distinct strike should hit");
        strikes.Resolve(7, 0, false, Vector2.zero, .9f, 6f, true);
        Require(!strikes.Resolve(7, 0, true, extended, 1f, 6f, true), "Limb hit cap failed");
        strikes.Reset();
        Require(strikes.Resolve(7, 0, true, extended, .1f, 6f, false), "Reset did not rearm the native strike");
        strikes.Resolve(7, 0, false, Vector2.zero, .2f, 6f, false);
        Require(!strikes.Resolve(7, 0, true, extended, .3f, 6f, false), "Native strike should remain single-hit");

        var proportions = new FighterProportions();
        Require(Math.Abs(proportions.FingertipReach / proportions.StraightHeight - .44f) < .0001f,
            "Shoulder to fingertip ratio is incorrect");
        Require(Math.Abs((proportions.Thigh + proportions.Shin) / proportions.StraightHeight - .491f) < .0001f,
            "Hip to ankle ratio is incorrect");
        Require(Math.Abs(proportions.Thigh - proportions.Shin) < .0001f, "Thigh and shin should be equal");
        Require(Math.Abs(proportions.UpperArm / proportions.Forearm - 1.27f) < .0001f, "Upper arm ratio is incorrect");
        Require(JointLimits.Get(JointId.RightHip, proportions).y == 178f, "Editor hip range does not match the fighter");
        Require(FighterKinematics.AttackCarryTarget(0f, -2.4f, FighterKinematics.AttackCarryDuration) == -2.4f,
            "Attack start lost incoming horizontal motion");
        Require(Math.Abs(FighterKinematics.AttackCarryTarget(0f, 2.4f, FighterKinematics.AttackCarryDuration * .5f) - 1.2f) < .0001f,
            "Attack inertia did not decay");
        Require(FighterKinematics.AttackCarryTarget(-1f, 2.4f, 0f) == -1f, "Carry did not return to normal movement");

        Require(SkillLoadout.AttackButtons == 3 && SkillLoadout.AttackCount == 15, "Three attack buttons must expose fifteen gestures");
        Require(SkillLoadout.Count == 20 && SkillLoadout.TotalCount == 25, "Legacy stored D slots must stay readable");
        var drag = new GuardDragState();
        Require(drag.Begin(0, 0) && drag.Selected == SkillGesture.Tap, "Guard press must enter center immediately");
        var dragPoints = new[] { new Vector2(1000, 0), new Vector2(1000, 40), new Vector2(1040, 40),
            new Vector2(1040, 0), new Vector2(1000, 0), Vector2.zero };
        var dragDirections = new[] { SkillGesture.Right, SkillGesture.Up, SkillGesture.Right,
            SkillGesture.Down, SkillGesture.Left, SkillGesture.Tap };
        for (int i = 0; i < dragPoints.Length; i++)
        {
            Require(drag.Move(dragPoints[i].x, dragPoints[i].y, out var direction), "Short turn after long drag was ignored");
            Require(direction == dragDirections[i], "Guard turned toward the original press instead of the latest direction");
            Require(!drag.Move(dragPoints[i].x, dragPoints[i].y, out _), "Stationary pointer reissued a guard transition");
        }
        drag.Begin(100, 100);
        Require(!drag.Move(107, 100, out _), "Small hand tremor must stay in center");
        Require(drag.Move(113, 100, out var responsive) && responsive == SkillGesture.Right, "Short guard drag is too insensitive");
        Require(!drag.Move(float.NaN, 0, out _) && drag.Selected == SkillGesture.Right, "Invalid coordinate altered guard");
        Require(GestureClassifier.GuardDirection(20, 21, SkillGesture.Right) == SkillGesture.Right, "Diagonal jitter retriggered guard");
        Require(GestureClassifier.GuardDirection(20, 23, SkillGesture.Right) == SkillGesture.Up, "Intentional diagonal crossing failed");
        drag.End();
        Require(!drag.Move(0, 1000, out _) && !drag.Active, "Released guard still responds to drag");
        Require(!drag.Begin(float.PositiveInfinity, 0) && !drag.Active, "Invalid guard press became active");
        Require(drag.Begin(5, 6) && drag.Selected == SkillGesture.Tap, "Fresh press did not reset the guard direction");
        var settings = new GuardSettings();
        foreach (HurtRegion region in Enum.GetValues(typeof(HurtRegion)))
        {
            Require(GuardRules.Damage(18, false, region, settings) == 18, "Unguarded damage changed");
            int guarded = GuardRules.Damage(18, true, region, settings);
            Require(region == HurtRegion.Head ? guarded == 18 : guarded < 18, "Guard region policy failed");
        }
        foreach (float x in new[] { -100f, -33f, 0f, 33f, 100f })
            foreach (float y in new[] { -100f, -33f, 0f, 33f, 100f })
            {
                bool outside = (double)x*x+(double)y*y > 32*32;
                Require(GestureClassifier.Resolve(x,y,.3f,out var gesture), "Held gesture rejected");
                Require(GestureClassifier.Resolve(x,y,.01f,out _) == !outside, "Fast drag must cancel");
                Require(!outside ? gesture == SkillGesture.Tap :
                    Math.Abs(x)>Math.Abs(y) ? gesture==(x>0?SkillGesture.Right:SkillGesture.Left)
                    : gesture==(y>0?SkillGesture.Up:SkillGesture.Down), "Wrong gesture direction");
            }
        Require(!GestureClassifier.Resolve(float.NaN,0,.2f,out _), "NaN gesture triggered");
        Require(ContactGeometry.Sweep(new Vector2(-3,0),new Vector2(3,0),new Vector2(0,-1),new Vector2(0,1),.25f,out var time), "Sweep missed thin limb");
        Require(Math.Abs(time-2.75f/6)<.0001, "Sweep did not return first contact");
        Require(!ContactGeometry.Sweep(new Vector2(-3,2),new Vector2(3,2),new Vector2(0,-1),new Vector2(0,1),.25f,out _), "Sweep caused phantom hit");
        Require(ContactGeometry.Sweep(Vector2.zero,Vector2.zero,Vector2.zero,Vector2.up,.1f,out time)&&time==0, "Stationary contact missed");
        var profile = new FighterProportions();
        var pose = new float[12]; pose[(int)JointId.LeftHip] = 100; pose[(int)JointId.LeftKnee] = -30;
        var points = new Vector2[11]; MovePoseMath.Evaluate(pose,points,profile);
        Require(Math.Abs(Vector2.Distance(points[7],new Vector2(-.07f,0))-profile.Thigh)<.0001, "Thigh length changed during pose");
        Require(Math.Abs(Vector2.Distance(points[7],points[8])-profile.Shin)<.0001, "Shin length changed during pose");
        var guard = MoveFactory.Guard();
        float cost = GuardRules.Cost(guard,profile,null,settings);
        Require(cost>0&&cost<GuardRules.MaxStamina, "Default guard must be affordable");
        var longer = MoveFactory.Clone(guard); longer.duration=1;
        foreach(var track in longer.tracks) track.keys.Add(new PoseKey{time=1,angle=track.keys[track.keys.Count-1].angle});
        Require(Math.Abs(GuardRules.Cost(longer,profile,null,settings)-cost)<.001, "Holding a still guard costs more");
        var complex = MoveFactory.Clone(guard);
        var shoulder=complex.tracks.Find(t=>t.joint==JointId.RightShoulder);
        shoulder.keys[1].angle=-120;shoulder.keys[2].angle=120;
        Require(GuardRules.Cost(complex,profile,null,settings)>cost,"Extra guard path did not cost more");
        Require(MoveValidator.Validate(Frames(20))==null,"20 frames rejected");
        Require(MoveValidator.Validate(Frames(21))!=null,"21 frames accepted");
        var union=Frames(20);union.tracks[0].keys[1].time+=.001f;
        Require(MoveValidator.Validate(union)!=null,"Only per-track frame counts were checked");

        var store = new MoveStore(directory);
        MoveDefinition first=null;
        for(int i=0;i<50;i++)
        {
            var move=i==0?guard:MoveFactory.Punch();
            if(first==null)first=move;
            Require(store.Save(move,out var reason),"Save failed before 50: "+reason);
        }
        Require(!store.Save(MoveFactory.Kick(),out _),"51st move accepted");
        var ids=new string[SkillLoadout.Count];
        for(int i=0;i<ids.Length;i++)ids[i]=SkillLoadout.DefaultId(i);
        ids[19]=first.id;
        Require(store.SaveBindings(ids,first.id,out _),"20-slot save failed");
        var restored=store.LoadBindings(out _,out var guardId);
        for(int i=0;i<20;i++)Require(restored[i]==ids[i],"Gesture binding round trip failed");
        Require(guardId==first.id,"Dedicated guard binding lost");
        Require(store.SaveLoadout(null,null,out _),"Legacy loadout API failed");
        Require(store.LoadBindings(out _,out guardId)[19]==first.id&&guardId==first.id,"Legacy save erased C/D or guard");
        first.name="Updated Guard";
        Require(store.Save(first,out _),"Updating at full capacity failed");
        string firstPath=Path.Combine(directory,first.id+".json");
        File.Delete(firstPath);
        Require(!store.Save(MoveFactory.Kick(),out _),"Backup-only move was not counted toward 50");
        Require(store.TryLoad(first.id,out _,out var warning)&&warning!=null,"Backup recovery failed");

        var legacyPath=Path.Combine(directory,"legacy-check");
        Directory.CreateDirectory(legacyPath);
        var legacy=Frames(21);string file=Path.Combine(legacyPath,legacy.id+".json");
        string original=JsonUtility.ToJson(legacy);File.WriteAllText(file,original);
        var legacyStore=new MoveStore(legacyPath);
        Require(legacyStore.TryLoad(legacy.id,out _,out warning)&&warning!=null,"Legacy move not preserved for editing");
        Require(!legacyStore.TryResolveBinding(legacy.id,out _,out _),"Oversized legacy move equipped");
        Require(!legacyStore.Save(legacy,out _),"Oversized legacy move resaved");
        Require(File.ReadAllText(file)==original,"Legacy original was changed");
        var settingsNow=new GuardSettings();
        Require(Math.Abs(GuardRules.Recover(0,false,GuardRules.ReleasedRecoverySeconds,settingsNow)
            - GuardRules.MaxStamina)<.001,
            "Released stamina did not fill in five seconds");
        Require(Math.Abs(GuardRules.Recover(0,true,GuardRules.HeldRecoverySeconds,settingsNow,100)
            - GuardRules.MaxStamina)<.001,
            "Held stamina did not fill in seven seconds");
        Require(GuardRules.Recover(GuardRules.MaxStamina-1,true,5,settingsNow)==GuardRules.MaxStamina,
            "Recovery exceeded capacity");
        for(int d=0;d<5;d++)
        {
            var gm=SkillLoadout.Builtin(SkillLoadout.DefaultGuardId(d));
            Require(MoveValidator.Validate(gm)==null&&gm.kind==MoveKind.Guard,"Invalid built-in guard direction");
            Require(GuardRules.Cost(gm,new FighterProportions(),null,null)<GuardRules.MaxStamina,
                "Unaffordable default guard direction");
        }
        Require(GestureClassifier.GuardDirection(0,80)==SkillGesture.Up,"Immediate held Up failed");
        Require(GestureClassifier.GuardDirection(-80,0)==SkillGesture.Left,"Immediate held Left failed");
        Require(GestureClassifier.GuardDirection(0,0)==SkillGesture.Tap,"Held center failed");
        Require(GuardRules.SameMotion(MoveFactory.Guard(),MoveFactory.Guard()),"Identical guard was charged repeatedly");

        var clock=new CombatTimeState(); clock.Hit();Require(clock.Scale==.18f,"Impact slow motion absent");
        clock.Advance(.04f); clock.Paused=true; clock.Advance(10);
        Require(clock.Scale==0&&clock.Age==.04f,"Pause consumed slow-motion time");
        clock.Paused=false;clock.Advance(.3f);Require(clock.Scale==1,"Impact speed not restored");
        clock.BeginKnockout();clock.Advance(.8f);clock.Hit();
        Require(!clock.RevealKnockout&&clock.Age==.8f,"Impact overwrote KO or KO appeared too early");
        clock.Advance(.3f);Require(clock.RevealKnockout&&!clock.RoundFinished,"KO banner timing incorrect");
        clock.Advance(.6f);Require(clock.RoundFinished,"KO never completed");
        clock.Reset();Require(clock.Scale==1&&!clock.Knockout,"Reset left slow motion active");
        Require(RoundResults.Evaluate(0,0)==RoundOutcome.Draw,"Simultaneous death was not a draw");
        Require(RoundResults.Evaluate(12,0)==RoundOutcome.PlayerWon,"Winner resolution failed");

        foreach(float side in new[]{-1f,1f})
            foreach(float rise in new[]{-100f,0f,100f})
                foreach(float mass in new[]{.5f,1f,3f,20f})
                {
                    var dir=ImpactMotion.Direction(new Vector2(side,rise),new Vector2(side,0));
                    var motion=ImpactMotion.Velocity(18,4.5f,mass,dir,true);
                    Require(motion.x*side>0,"Knockback reversed direction");
                    Require(Math.Abs(motion.x)<=4.8f&&motion.y>=0&&motion.y<=.55f,"KO launched too high or too fast");
                    Require(Math.Abs(motion.x)>motion.y*4,"KO motion is not mostly horizontal");
                    if(rise<=0)Require(motion.y==0,"A downward hit launched upward");
                }
        var combos=new bool[25];combos[4]=combos[11]=combos[20]=combos[24]=true;
        var guardSet=new string[5];for(int i=0;i<5;i++)guardSet[i]=SkillLoadout.DefaultGuardId(i);
        Require(SkillLoadout.ApplySelection(first.id,MoveKind.Guard,combos,ids,guardSet,out var selectedSkills,out var selectedGuards),"Full save combinations rejected");
        Require(selectedSkills[4]==first.id&&selectedSkills[11]==first.id&&selectedGuards[0]==first.id&&selectedGuards[4]==first.id,"Multiple save choices lost");
        Require(selectedSkills[5]==ids[5]&&selectedGuards[2]==guardSet[2],"Unselected slots changed");
        Require(!SkillLoadout.ApplySelection(first.id,MoveKind.Kick,combos,ids,guardSet,out _,out _),"Kick assigned to held guard");

        var migrationPath=Path.Combine(directory,"five-guard-check");Directory.CreateDirectory(migrationPath);
        var migratedStore=new MoveStore(migrationPath);
        var legacyGuard=MoveFactory.Guard();Require(migratedStore.Save(legacyGuard,out _),"Legacy guard fixture save failed");
        var legacyIds=new string[20];for(int i=0;i<20;i++)legacyIds[i]=SkillLoadout.DefaultId(i);legacyIds[19]=legacyGuard.id;
        File.WriteAllText(Path.Combine(migrationPath,"loadout.json"),JsonSerializer.Serialize(new{schemaVersion=2,gestures=legacyIds,guard=legacyGuard.id}));
        var migratedSkills=migratedStore.LoadGestureBindings(out _,out var migratedGuards);
        Require(migratedGuards[0]==legacyGuard.id,"Legacy center guard was lost");
        for(int i=0;i<20;i++)Require(migratedSkills[i]==legacyIds[i],"Legacy A-D combination was lost");
        for(int i=1;i<5;i++)Require(migratedGuards[i]==SkillLoadout.DefaultGuardId(i),"Legacy migration lost default guard direction");
        migratedGuards[4]=legacyGuard.id;
        Require(migratedStore.SaveGestureBindings(migratedSkills,migratedGuards,out _),"Five guard bindings not saved");
        migratedStore.LoadGestureBindings(out _,out var reloadedGuards);
        for(int i=0;i<5;i++)Require(reloadedGuards[i]==migratedGuards[i],"Guard direction round trip failed");
        Require(migratedStore.SaveLoadout(null,null,out _),"Old loadout API failed with five guards");
        migratedStore.LoadGestureBindings(out _,out reloadedGuards);Require(reloadedGuards[4]==legacyGuard.id,"Old API erased a guard direction");
        string currentLoadout=File.ReadAllText(Path.Combine(migrationPath,"loadout.json"));
        migratedGuards[2]=SkillLoadout.Kick;
        Require(!migratedStore.SaveGestureBindings(migratedSkills,migratedGuards,out _),"Non-guard persisted in guard slot");
        Require(File.ReadAllText(Path.Combine(migrationPath,"loadout.json"))==currentLoadout,"Rejected guard write changed original loadout");
        return checks+" external C# checks passed; default guard cost "+cost.ToString("0.00")+" ST. Unity JSON is substituted only in this external data check.";
    }
}
