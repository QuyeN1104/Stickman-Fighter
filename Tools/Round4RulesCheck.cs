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

public static class Round4RulesCheck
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
        return checks+" external C# checks passed; default guard cost "+cost.ToString("0.00")+" ST. Unity JSON is substituted only in this external data check.";
    }
}
