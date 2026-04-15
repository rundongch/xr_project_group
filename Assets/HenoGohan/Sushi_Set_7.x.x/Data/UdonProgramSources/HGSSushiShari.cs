
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;
using HenoScript;

namespace HenoScript 
{
    public class HGSSushiShari : UdonSharpBehaviour
    {
        [Header("This")]
        [UdonSynced] int fetchedNetaID; ///同期用
        [SerializeField] Mesh[] meshArray;
        MeshCollider thisMeshCollider;

        bool initialized;
        int nigiriCount;

        [Header("Effect")]
        [SerializeField] AudioSource nigiriAudioSource;
        [SerializeField] AudioClip nigiriAudioClip;
        [SerializeField] AudioClip guchaAudioClip;
        [SerializeField] AudioClip petanAudioClip;
        [SerializeField] ParticleSystem nigiriParticle;

        [Header("Other")]
        [SerializeField] MeshFilter modelMeshFilter;

        void OnEnable()
        {
            if (!initialized) { Initialize(); }
        }

        public void Initialize()
        {
            thisMeshCollider = GetComponent<MeshCollider>();

            initialized = true;
        }

        public override void OnDeserialization()
        {
            ///見た目を同期///
            modelMeshFilter.mesh = meshArray[fetchedNetaID];

            ///メッシュコライダーを更新///
            thisMeshCollider.sharedMesh = meshArray[fetchedNetaID];
        }

        public override void OnPickupUseDown()
        {
            ///握るごとにカウント+1
            switch (fetchedNetaID)
            {
                case 0:
                    break;

                case 13:
                    break;

                default:
                    return;
            }
                
            nigiriCount++;

            ///10回目なら握りすぎ処理へ
            if (nigiriCount == 10) 
            {
                ///グチャ音
                SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(NigirisugiSound));  
                
                ///握りすぎの見た目に変更
                fetchedNetaID = 14;
                RequestSerialization();
                OnDeserialization();

                return;
            }

            ///4回目なら形状変化
            if (nigiriCount == 4)
            {
                ///握った見た目に変更
                fetchedNetaID = 13;
                RequestSerialization();
                OnDeserialization();
            }

            ///全員のもとで音とパーティクルを再生
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(NigiriEffects));
        }

        public override void OnDrop()
        {
            nigiriCount = 0;
        }

        public void OnTriggerEnter(Collider other)
        {
            if (!Utilities.IsValid(Networking.LocalPlayer)) { return; } ///Local Playerバグ回避
            if (!Networking.IsOwner(this.gameObject)) { return; } ///オーナー以外はreturn
            HGSSushiNeta _hGSSushiNeta = other.GetComponent<HGSSushiNeta>(); 
            if (!Utilities.IsValid(_hGSSushiNeta)) { return; } ///ネタ側スクリプト有無でreturn
            if (fetchedNetaID != 13) { return; } ///握り状態でなければreturn

            /// fetchedNetaIDを取得して同期
            fetchedNetaID = (int)_hGSSushiNeta.sushiNetaID;
            RequestSerialization();
            OnDeserialization();

            ///全員の下でペタン音を鳴らす///
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(PetanSound));

            ///Otherをリセット///
            UdonBehaviour _otherUdon = other.GetComponent<UdonBehaviour>();
            _otherUdon.SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, "State7_Reset");
        }

        /// <summary>
        /// 以下オリジナルイベント系
        /// </summary>

        public void NigiriEffects()
        {
            nigiriAudioSource.PlayOneShot(nigiriAudioClip);
            nigiriParticle.Play();
        }

        public void NigirisugiSound()
        {
            nigiriAudioSource.PlayOneShot(guchaAudioClip);
        }

        public void PetanSound()
        {
            nigiriAudioSource.PlayOneShot(petanAudioClip);
        }

        ///Coreから呼ばれる///
        public void State7_Reset_Inh()
        {
            ///変数を初期化///
            nigiriCount = 0;
            fetchedNetaID = 0;

            ///見た目を初期化///
            modelMeshFilter.mesh = meshArray[0];
        }
    }

}


