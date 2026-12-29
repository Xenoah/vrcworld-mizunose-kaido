using UdonSharp;
using VRC.SDKBase;

// Static shop seats use the SDK's own occupancy and standard exit handling.
// The station, trigger and this interactable must live on the same object.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class HidaRestSeat : UdonSharpBehaviour
{
    public override void Interact()
    {
        VRCPlayerApi who = Networking.LocalPlayer;
        if (Utilities.IsValid(who) && who.isLocal) who.UseAttachedStation();
    }
}
