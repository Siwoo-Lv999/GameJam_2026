using System;
using UnityEngine;
using _LumenLib;
using _LumenLib.FsmSystem.Runtime;

namespace Members.KJS._01.Scripts
{
    public class Enemy : MonoBehaviour
    {
        [SerializeField] private EnemyInfoSo enemyInfoSo;
        private StateMachine _stateMachine;
        [SerializeField]private StateListSO stateList;

        private void Start()
        {
            _stateMachine = new StateMachine(gameObject, stateList.states);
        }
    }
}