using UnityEngine;
using UnityEngine.UI;
using TheLastShift.Inventory;
using TheLastShift.UI;
namespace TheLastShift.Progression
{
    // This view delegates all overlay transitions and cursor ownership to UIStateManager.
    public sealed class PuzzlePanel : MonoBehaviour
    {
        [SerializeField] private UIStateManager uiState;
        [SerializeField] private FuseBoxController fuseBox;
        [SerializeField] private KeypadController keypad;
        [SerializeField] private GameObject root, fuseControls, keypadControls;
        [SerializeField] private Text title, enteredDigits, feedback, slot01Text, slot02Text;
        [SerializeField] private Button slot01,slot02,clear,delete,confirm,close;
        [SerializeField] private Button[] digitButtons;
        private PlayerInventory activeInventory;
        internal Transform OverlayParent => root.transform.parent;
        internal FieldWorkstation Workstation {get;set;}
        private bool dateVerified;
        private bool fuseMode;
        private string digits="";
        internal bool EnteringCode => IsOpen && !fuseMode;
        public string Digits=>digits;
        private bool IsOpen=>uiState!=null&&uiState.State==UIState.Puzzle&&root!=null&&root.activeSelf;
        private void Awake()
        {
            fuseBox.OpenRequested+=OpenFuse;keypad.OpenRequested+=OpenKeypad;
            slot01.onClick.AddListener(()=>Install("fuse_01"));slot02.onClick.AddListener(()=>Install("fuse_02"));
            for(int i=0;i<digitButtons.Length;i++){int digit=i;digitButtons[i].onClick.AddListener(()=>AppendDigit(digit));}
            clear.onClick.AddListener(Clear);delete.onClick.AddListener(Delete);confirm.onClick.AddListener(Confirm);
            close.onClick.AddListener(()=>uiState.CloseOverlay());root.SetActive(false);
        }
        internal void ApplyDossierAppearance(Font font)
        {
            root.GetComponent<Image>().color=EchoDossierLayout.Paper;
            var plate=(RectTransform)keypadControls.transform;
            EchoDossierLayout.Block(plate,"D10_TerminalHousing",EchoDossierLayout.Field,570,586,0,5,true);
            var inset=EchoDossierLayout.Block(plate,"D9_TerminalDisplay",EchoDossierLayout.Deep,530,112,0,230);
            inset.transform.SetSiblingIndex(1);
            EchoDossierLayout.Label(plate,font,"D10_DisplayLabel","ECHO  /  MÃ TRUY CẬP",21,476,26,0,263,EchoUIStyle.Accent);
            EchoDossierLayout.Place(enteredDigits.rectTransform,490,72,0,216);
            enteredDigits.fontSize=55;enteredDigits.fontStyle=FontStyle.Bold;enteredDigits.color=EchoUIStyle.Ink;
            title.fontStyle=FontStyle.Bold;
            for(int i=0;i<digitButtons.Length;i++)
            {
                int index=i==0?10:i-1;
                StyleKey(digitButtons[i],162,64,(index%3-1)*176,117-index/3*78,31);
            }
            StyleKey(clear,162,64,-176,-117,21);
            StyleKey(delete,162,64,176,-117,21);
            StyleKey(confirm,514,64,0,-210,25,true);
            var size=((RectTransform)close.transform).sizeDelta;
            ((RectTransform)close.transform).sizeDelta=new Vector2(Mathf.Max(size.x,62),Mathf.Max(size.y,62));
            EchoDossierLayout.Block(plate,"D9_TerminalRule",EchoDossierLayout.Rule,514,2,0,-165);
        }
        private static void StyleKey(Button button,float width,float height,float x,float y,int textSize,bool primary=false)
        {
            EchoDossierLayout.Action(button,width,height,x,y,primary);
            var colors=button.colors;
            colors.normalColor=primary?new Color32(59,91,74,255):new Color32(23,37,33,255);
            colors.highlightedColor=new Color32(56,85,72,255);
            colors.selectedColor=new Color32(82,112,95,255);
            colors.pressedColor=new Color32(44,63,52,255);
            button.colors=colors;
            var label=button.GetComponentInChildren<Text>(true);
            label.fontSize=textSize;
            label.fontStyle=FontStyle.Bold;
            EchoDossierLayout.Block(button.transform,"D9_KeyShoulder",EchoDossierLayout.Rule,width-22,2,0,-26);
        }
        private void OnDestroy(){if(fuseBox!=null)fuseBox.OpenRequested-=OpenFuse;if(keypad!=null)keypad.OpenRequested-=OpenKeypad;}
        public bool OpenFuse(PlayerInventory inventory)=>Workstation && Workstation.OpenPower(inventory,fuseBox);
        public bool OpenKeypad(PlayerInventory inventory)=>Workstation && Workstation.OpenCode(inventory,this);
        internal bool OpenCodeEntry(PlayerInventory inv,bool sourceVerified){dateVerified=sourceVerified;return Open(inv,false);}
        private bool Open(PlayerInventory inventory,bool isFuse)
        {
            if(!uiState.TryOpenPuzzle(root,close.gameObject))return false;
            activeInventory=inventory;fuseMode=isFuse;digits="";
            fuseControls.SetActive(isFuse);keypadControls.SetActive(!isFuse);
            title.text=isFuse?"KỸ THUẬT / HỘP CẦU CHÌ":"ECHO / TRUY CẬP KHẨN CẤP";
            feedback.text=isFuse?"Chọn từng khe để lắp cầu chì đã tìm thấy.":"Nhập mã 4 chữ số. Tham khảo hồ sơ tại phòng 201.";
            Refresh();return true;
        }
        public void Install(string id){if(!IsOpen||!fuseMode)return;fuseBox.TryInstall(id,activeInventory);feedback.text=fuseBox.LastFeedback;Refresh();}
        public void AppendDigit(int digit){if(!IsOpen||fuseMode||digit<0||digit>9||digits.Length>=4)return;digits+=digit.ToString();Refresh();}
        public void Clear(){if(!IsOpen||fuseMode)return;digits="";feedback.text="";Refresh();}
        public void Delete(){if(!IsOpen||fuseMode)return;if(digits.Length>0)digits=digits.Substring(0,digits.Length-1);Refresh();}
        public void Confirm(){if(!IsOpen||fuseMode)return;bool ok=keypad.TrySubmit(digits);if(ok && dateVerified) keypad.RecordDateRule();feedback.text=keypad.LastFeedback;feedback.color=ok?new Color(.47f,.77f,.85f):new Color(.85f,.38f,.38f);}
        private void Refresh()
        {
            enteredDigits.text=string.Join("  ",digits.PadRight(4,'–').ToCharArray());
            slot01Text.text="FUSE 01  /  "+(fuseBox.IsInstalled("fuse_01")?"ĐÃ LẮP":"LẮP CẦU CHÌ");
            slot02Text.text="FUSE 02  /  "+(fuseBox.IsInstalled("fuse_02")?"ĐÃ LẮP":"LẮP CẦU CHÌ");
            slot01.interactable=!fuseBox.IsInstalled("fuse_01");slot02.interactable=!fuseBox.IsInstalled("fuse_02");
            feedback.color=new Color(.90f,.93f,.95f);
        }
    }
}
