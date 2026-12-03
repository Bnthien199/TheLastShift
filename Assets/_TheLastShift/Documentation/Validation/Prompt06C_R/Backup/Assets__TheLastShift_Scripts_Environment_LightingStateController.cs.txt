using System;
using UnityEngine;
using TheLastShift.Progression;
namespace TheLastShift.Environment
{
    [DisallowMultipleComponent]
    public sealed class LightingStateController : MonoBehaviour
    {
        [Serializable] public sealed class Circuit
        {
            public Light light;
            [Min(0)] public float emergencyIntensity=.5f;
            [Min(0)] public float poweredIntensity=1.8f;
            public Renderer diffuser;
            public Color emissionColor=new Color(.48f,.65f,.7f);
        }
        [SerializeField] private GameProgressionManager progression;
        [SerializeField] private Circuit[] circuits=Array.Empty<Circuit>();
        public bool IsPowered {get;private set;}
        public int CircuitCount => circuits.Length;
        private MaterialPropertyBlock properties;
        private void OnEnable()
        {
            if(progression!=null) progression.FlagChanged+=OnFlag;
            RefreshPowerState();
        }
        private void OnDisable(){if(progression!=null) progression.FlagChanged-=OnFlag;}
        private void OnFlag(string flag){if(flag==GameProgressionManager.PowerRestored) RefreshPowerState();}
        public void RefreshPowerState()
        {
            IsPowered=progression!=null && progression.IsFlagSet(GameProgressionManager.PowerRestored);
            if(properties==null) properties=new MaterialPropertyBlock();
            foreach(var circuit in circuits)
            {
                if(circuit==null) continue;
                float value=Mathf.Max(0,IsPowered?circuit.poweredIntensity:circuit.emergencyIntensity);
                if(circuit.light!=null){circuit.light.intensity=value;circuit.light.enabled=value>0;}
                if(circuit.diffuser==null)continue;
                circuit.diffuser.GetPropertyBlock(properties);
                properties.SetColor("_EmissionColor",circuit.emissionColor*(IsPowered?.8f:.12f));
                circuit.diffuser.SetPropertyBlock(properties);
            }
        }
    }
}