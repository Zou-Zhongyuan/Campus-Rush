using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

internal static class CourierAnimations
{
    const string Folder="Assets/Animations/";
    internal static void Bake()
    {
        Directory.CreateDirectory(Folder);
        var idle=Clip("Idle",1.3f,1,1.06f,0);
        var move=Clip("Move",.42f,1.04f,.92f,7);
        var dash=Clip("Dash",.19f,1.29f,.78f,-12);
        foreach(string name in new[]{"RiderUnit","Pedestrian"})
        {
            var path=Folder+name+".controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if(!controller)
            {
                controller=AnimatorController.CreateAnimatorControllerAtPath(path);
                controller.AddParameter("Speed",AnimatorControllerParameterType.Float);
                controller.AddParameter("Dashing",AnimatorControllerParameterType.Bool);
                var machine=controller.layers[0].stateMachine;
                var rest=machine.AddState("Idle",new Vector3(240,40));
                var run=machine.AddState("Move",new Vector3(500,40));
                var boost=machine.AddState("Dash",new Vector3(370,170));
                machine.defaultState=rest;
                rest.motion=idle; run.motion=move; boost.motion=dash;
                Link(rest,run,false,true); Link(run,rest,false,false);
                Link(rest,boost,true); Link(run,boost,true);
                Link(boost,run,false,true); Link(boost,rest,false,false);
                EditorUtility.SetDirty(controller);
            }
        }
        AssetDatabase.SaveAssets();
    }

    static AnimationClip Clip(string name,float duration,float x,float y,float tilt)
    {
        string path=Folder+name+".anim";
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if(!clip)
        {
            clip=new AnimationClip {frameRate=60};
            AssetDatabase.CreateAsset(clip,path);
        }
        bool fast=name=="Dash";
        void Curve(string field,float a,float b) =>
            clip.SetCurve("",typeof(Transform),field,new AnimationCurve(
                new Keyframe(0,a),new Keyframe(duration*.5f,b),new Keyframe(duration,a)));
        Curve("m_LocalScale.x",fast?1.18f:1,x);
        Curve("m_LocalScale.y",fast?.88f:1,y);
        Curve("m_LocalScale.z",1,1);
        Curve("localEulerAnglesRaw.z",fast?-8:-tilt,tilt);
        var settings=AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime=true;
        AnimationUtility.SetAnimationClipSettings(clip,settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    static void Link(AnimatorState a,AnimatorState b,bool dash,bool? moving=null)
    {
        var link=a.AddTransition(b);
        link.hasExitTime=false;
        link.duration=.06f;
        link.AddCondition(dash?AnimatorConditionMode.If:AnimatorConditionMode.IfNot,0,"Dashing");
        if(moving.HasValue) link.AddCondition(moving.Value?AnimatorConditionMode.Greater:AnimatorConditionMode.Less,.1f,"Speed");
    }
}
