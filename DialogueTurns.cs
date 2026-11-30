using System;
using System.Collections.Generic;
using System.Threading;

namespace BaliDesktop
{
    enum DialoguePhase { Reading, Listening, Transcribing, Interpreting, Processing, Streaming, Approval, Clarifying, Executing, Speaking, Complete, Error, Cancelled }
    sealed class DialogueTurn
    {
        public readonly Guid Id=Guid.NewGuid();
        public readonly Guid Session;
        public readonly string Channel, Input;
        public string Operation, Result, Error, Confirmation, Partial;
        public DialoguePhase Phase=DialoguePhase.Interpreting;
        CancellationTokenSource operation;
        public DialogueTurn(Guid session,string channel,string input){Session=session;Channel=channel;Input=input;}
        public bool Pending {get{return Phase!=DialoguePhase.Complete && Phase!=DialoguePhase.Error && Phase!=DialoguePhase.Cancelled;}}
        public void Own(CancellationTokenSource source,string name){operation=source;Operation=name;}
        public void Release(CancellationTokenSource source){if(operation==source)operation=null;}
        public bool Cancel(){if(operation==null || operation.IsCancellationRequested)return false;operation.Cancel();Phase=DialoguePhase.Cancelled;return true;}
    }
    sealed class DialogueCoordinator
    {
        readonly Dictionary<string,DialogueTurn> current=new Dictionary<string,DialogueTurn>(StringComparer.Ordinal);
        public Guid Session{get;private set;}
        public DialogueCoordinator(){Session=Guid.NewGuid();}
        public DialogueTurn Begin(string channel,string input)
        {var value=new DialogueTurn(Session,channel,input);current[channel]=value;return value;}
        public DialogueTurn Find(string channel){DialogueTurn value;return current.TryGetValue(channel,out value)?value:null;}
        public bool Cancel(string channel){var value=Find(channel);return value!=null && value.Cancel();}
        public void Reset(){current.Clear();Session=Guid.NewGuid();}
    }
    sealed partial class BaliApp
    {
        readonly DialogueCoordinator dialogue=new DialogueCoordinator();
        DialogueTurn routedTurn, onlineDialogue, spokenDialogue;
        string TypedOrigin {get{return routedTurn==null || routedTurn.Channel=="voz"?"texto":routedTurn.Channel;}}
        bool TextVoiceEnabled {get{return (routedTurn!=null && routedTurn.Channel=="chat" || compactTypedContext)?settings.Experience.CompactResponse!=0:settings.Voice;}}
        void CancelDialogue(string channel)
        {
            bool cancelled=dialogue.Cancel(channel);
            if(WorkflowAwaitsAnswer(channel)){CloseWorkflowApproval(channel);cancelled=true;}
            if(desktopPending!=null && desktopPendingOrigin==channel){ClearDesktopPending(channel);cancelled=true;}
            if(toolsRouter.AwaitsApproval(channel,DateTime.Now) || toolsRouter.AwaitsTime(channel,DateTime.Now))
            {toolsRouter.Cancel(channel);cancelled=true;}
            if(channel=="voz" && (floatingActive || spokenDialogue!=null && spokenDialogue.Channel==channel))
            {
                EndFloating();StopListening();StopPlayback();cancelled=true;
            }
            if(channel=="texto" && !floatingActive && (capture!=null || transcription!=null)){StopListening();cancelled=true;}
            if(spokenDialogue!=null && spokenDialogue.Channel==channel && (speaking || speechPending))
            {StopPlayback();cancelled=true;}
            if(channel=="chat" && compactVoiceTurn)
            {compactVoiceTurn=false;CancelDialogue("voz");cancelled=true;}
            if(cancelled)
            {
                var current=dialogue.Find(channel);if(current!=null)current.Phase=DialoguePhase.Cancelled;
                SetDialogueStatus(null,"Turno cancelado.");
            }
            RefreshCompact();
        }
        void NewDialogue()
        {
            if(busyConversation || floatingActive || capture!=null || transcription!=null || desktopWork!=null ||
                workflowCurrent!=null || computerWork!=null || visualWork!=null || connectorRunning.Count>0 ||
                DesktopAwaitsAnswer() || desktopPending!=null || workflowPending!=null || ComputerAwaiting || VisualAwaitsReply() ||
                toolsRouter.AwaitsApproval("texto",DateTime.Now) || toolsRouter.AwaitsApproval("chat",DateTime.Now) || toolsRouter.AwaitsApproval("voz",DateTime.Now) ||
                toolsRouter.AwaitsTime("texto",DateTime.Now) || toolsRouter.AwaitsTime("chat",DateTime.Now) || toolsRouter.AwaitsTime("voz",DateTime.Now))
            {SetDialogueStatus(null,"Completa o cancela la operación pendiente antes de limpiar la conversación.");return;}
            StopPlayback();voiceSession.Clear();session.Clear();dialogue.Reset();lastSpoken=null;
            ResetContextMemorySession();
            compactStarted=false;compactExpanded=false;
            RefreshTranscript();
            SetDialogueStatus(null,"Conversación nueva. Tus recuerdos aprobados siguen disponibles.");
        }
    }
}
