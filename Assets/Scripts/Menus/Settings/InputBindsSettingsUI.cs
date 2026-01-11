using System.Collections;
using System.Collections.Generic;
using Core.Input.Models;
using Ninja.Core.EventDriven;
using Ninja.Core.Input;
using Ninja.Core.Input.Events;
using Ninja.Core.Settings.Events;
using Ninja.Core.Settings.Models;
using Ninja.Menus.Settings.Helpers;
using Ninja.Menus.Settings.Settings;
using Ninja.Utils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using static Core.Input.Models.InputActionIds;

namespace Ninja.Menus.Settings
{
    /// <summary>
    /// UI-компонент для управления привязками клавиш.
    /// </summary>
    [DisallowMultipleComponent]
    public class InputBindsSettingsUI : MonoBehaviour, IUiUpdateGuardTarget, ISettingCategory
    {
        #region Constants
        private static readonly string[] AllowedActions = { Move, Run, Crouch };
        #endregion

        #region Serialized Fields
        [Header("UI Controls")]
        [SerializeField] private ScrollRect bindingsScrollView;
        [SerializeField] private Transform bindingsContainer;
        [SerializeField] private GameObject bindItemPrefab;
        #endregion

        #region Private Fields
        private SubscriptionToken? _settingsChangedToken;
        private SubscriptionToken? _rebindCompletedToken;
        private bool _isSubscribed;
        private bool _isUpdatingUI;
        private InputBindsSettings _currentInputBinds;
        private readonly List<InputBindItemUI> _bindItems = new();
        private Coroutine _refreshCoroutine;
        private bool _isListPopulated;
        #endregion

        #region Unity Lifecycle
        private void OnEnable()
        {
            SubscribeToEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromEvents();
            StopRunningCoroutines();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
            StopRunningCoroutines();
            ClearBindingsList();
        }
        #endregion

        #region Event Subscription
        private void SubscribeToEvents()
        {
            if (_isSubscribed)
                return;

            if (!EventController.HasInstance)
            {
                EventController.WaitInitialized(SubscribeToEvents);
                return;
            }

            _settingsChangedToken = EventController.Instance.Subscribe<SettingsChanged>(OnSettingsChanged);
            _rebindCompletedToken = EventController.Instance.Subscribe<RebindCompleted>(OnRebindCompleted);
            _isSubscribed = true;
        }

        private void UnsubscribeFromEvents()
        {
            if (!_isSubscribed)
                return;

            if (!EventController.HasInstance)
            {
                _settingsChangedToken = null;
                _rebindCompletedToken = null;
                _isSubscribed = false;
                return;
            }

            if (_settingsChangedToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_settingsChangedToken.Value);
                _settingsChangedToken = null;
            }

            if (_rebindCompletedToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_rebindCompletedToken.Value);
                _rebindCompletedToken = null;
            }

            _isSubscribed = false;
        }
        #endregion

        #region Event Handlers
        private void OnSettingsChanged(SettingsChanged evt)
        {
            if (evt.Data?.InputBinds == null)
                return;

            _currentInputBinds = evt.Data.InputBinds.Clone();
            
            if (!string.IsNullOrEmpty(_currentInputBinds.OverridesJson))
            {
                LoadBindingOverrides(_currentInputBinds.OverridesJson);
            }
            
            EnsureInitializedAndBuildListIfNeeded();
        }

        private void OnRebindCompleted(RebindCompleted evt)
        {
            if (_currentInputBinds == null)
                return;

            var newInputBinds = _currentInputBinds.Clone();
            newInputBinds.OverridesJson = evt.OverridesJson;
            
            PublishInputBindsSettingsChanged(newInputBinds);
            ScheduleRefreshBindItems();
        }
        #endregion

        #region UI Update Methods
        private void EnsureInitializedAndBuildListIfNeeded()
        {
            if (!ValidateInputManager())
                return;

            using var _ = new UiUpdateGuard(this);

            if (!_isListPopulated)
            {
                BuildBindingsList();
            }
            else
            {
                RefreshAllBindItems();
            }
        }

        private bool ValidateInputManager()
        {
            if (!InputManager.HasInstance)
            {
                InputManager.WaitInitialized(EnsureInitializedAndBuildListIfNeeded);
                return false;
            }

            if (!InputManager.IsInitialized)
            {
                InputManager.WaitInitialized(EnsureInitializedAndBuildListIfNeeded);
                return false;
            }

            var inputManager = InputManager.Instance;
            if (inputManager == null || inputManager.GetInputActionAsset() == null)
            {
                return false;
            }

            return true;
        }

        private void BuildBindingsList()
        {
            if (bindingsContainer == null || bindItemPrefab == null)
            {
                GameLogger.Warning(this.name, "bindingsContainer or bindItemPrefab is not assigned");
                return;
            }

            var inputManager = InputManager.Instance;
            var gameplayMap = inputManager.GetActionMap(ActionMap_Gameplay);
            if (gameplayMap == null)
            {
                GameLogger.Warning(this.name, $"Action map '{ActionMap_Gameplay}' not found");
                return;
            }

            ClearBindingsList();

            var viewModels = BuildBindingsViewModels(gameplayMap);
            foreach (var vm in viewModels)
            {
                CreateItem(vm);
            }

            _isListPopulated = true;
        }

        private List<BindingViewModel> BuildBindingsViewModels(InputActionMap gameplayMap)
        {
            var viewModels = new List<BindingViewModel>();
            var allowedActionsSet = new HashSet<string>(AllowedActions);

            foreach (var actionName in allowedActionsSet)
            {
                var action = gameplayMap.FindAction(actionName);
                if (action == null || action.bindings.Count == 0)
                    continue;

                if (actionName == Move)
                {
                    var moveBindings = EnumerateMoveCompositeParts(action);
                    viewModels.AddRange(moveBindings);
                }
                else
                {
                    var regularBindings = EnumerateRegularBindings(action, actionName);
                    viewModels.AddRange(regularBindings);
                }
            }

            return viewModels;
        }

        private List<BindingViewModel> EnumerateMoveCompositeParts(InputAction action)
        {
            var viewModels = new List<BindingViewModel>();
            var processedPartNames = new HashSet<string>();
            
            int compositeStartIndex = FindCompositeStartIndex(action);
            if (compositeStartIndex < 0)
                return viewModels;

            for (int i = compositeStartIndex + 1; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                
                if (!binding.isPartOfComposite)
                    break;

                if (!BindingHelper.IsKeyboardBinding(binding) || 
                    !BindingHelper.HasRealKeyboardKey(binding))
                    continue;

                if (!string.IsNullOrEmpty(binding.name) && processedPartNames.Contains(binding.name))
                    continue;

                if (!string.IsNullOrEmpty(binding.name))
                {
                    processedPartNames.Add(binding.name);
                }

                viewModels.Add(new BindingViewModel
                {
                    Action = action,
                    BindingIndex = i,
                    ActionName = Move,
                    Binding = binding
                });
            }

            return viewModels;
        }

        private List<BindingViewModel> EnumerateRegularBindings(InputAction action, string actionName)
        {
            var viewModels = new List<BindingViewModel>();

            for (int i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                
                if (binding.isComposite || binding.isPartOfComposite)
                    continue;

                if (!BindingHelper.IsKeyboardBinding(binding))
                    continue;

                viewModels.Add(new BindingViewModel
                {
                    Action = action,
                    BindingIndex = i,
                    ActionName = actionName,
                    Binding = binding
                });
            }

            return viewModels;
        }

        private int FindCompositeStartIndex(InputAction action)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                if (action.bindings[i].isComposite)
                    return i;
            }
            return -1;
        }

        private void CreateItem(BindingViewModel vm)
        {
            if (vm.Action == null)
                return;

            var itemObj = Instantiate(bindItemPrefab, bindingsContainer);
            var itemUI = itemObj.GetComponent<InputBindItemUI>();
            
            if (itemUI == null)
            {
                GameLogger.Warning(this.name, "InputBindItemUI component not found on prefab");
                Destroy(itemObj);
                return;
            }

            string displayName = GetDisplayName(vm.ActionName, vm.Binding);
            string localizationKey = GetLocalizationKey(vm.ActionName, vm.Binding);
            
            if (!TrySetLocalizationKey(itemObj, localizationKey))
            {
                // Логирование уже внутри TrySetLocalizationKey
            }

            itemUI.Initialize(vm.Action, vm.BindingIndex, displayName);
            _bindItems.Add(itemUI);
        }

        private void RefreshAllBindItems()
        {
            foreach (var item in _bindItems)
            {
                if (item != null)
                {
                    item.UpdateBindButtonText();
                }
            }
        }

        private void ScheduleRefreshBindItems()
        {
            StopRunningCoroutines();
            _refreshCoroutine = StartCoroutine(RefreshBindItemsDelayedCoroutine());
        }

        private IEnumerator RefreshBindItemsDelayedCoroutine()
        {
            yield return null;
            RefreshAllBindItems();
            _refreshCoroutine = null;
        }

        private void StopRunningCoroutines()
        {
            if (_refreshCoroutine != null)
            {
                StopCoroutine(_refreshCoroutine);
                _refreshCoroutine = null;
            }
        }

        private void ClearBindingsList()
        {
            foreach (var item in _bindItems)
            {
                if (item != null && item.gameObject != null)
                {
                    Destroy(item.gameObject);
                }
            }
            _bindItems.Clear();
            _isListPopulated = false;
        }
        #endregion

        #region Helper Methods
        private string GetDisplayName(string actionName, InputBinding binding)
        {
            if (binding.isPartOfComposite && !string.IsNullOrEmpty(binding.name))
            {
                return $"{actionName} - {binding.name}";
            }

            return actionName switch
            {
                Move => "Move",
                Run => "Run",
                Crouch => "Crouch",
                _ => actionName
            };
        }

        private string GetLocalizationKey(string actionName, InputBinding binding)
        {
            if (actionName == Move && binding.isPartOfComposite && !string.IsNullOrEmpty(binding.name))
            {
                return binding.name.ToLower() switch
                {
                    "up" => "moveUp",
                    "down" => "moveDown",
                    "left" => "moveLeft",
                    "right" => "moveRight",
                    _ => actionName.ToLower()
                };
            }

            return actionName.ToLower() switch
            {
                Run => "run",
                Crouch => "crouch",
                _ => actionName.ToLower()
            };
        }

        private bool TrySetLocalizationKey(GameObject itemObj, string localizationKey)
        {
            if (string.IsNullOrEmpty(localizationKey) || itemObj == null)
                return false;

            var localizeComponent = itemObj.GetComponent<LocalizeStringEvent>() 
                                    ?? itemObj.GetComponentInChildren<LocalizeStringEvent>();

            if (localizeComponent == null)
            {
                GameLogger.Warning(this.name, $"LocalizeStringEvent not found for key '{localizationKey}'");
                return false;
            }

            try
            {
                var stringRef = localizeComponent.StringReference;
                if (!string.IsNullOrEmpty(stringRef.TableReference.TableCollectionName))
                {
                    stringRef.TableEntryReference = localizationKey;
                }
                else
                {
                    stringRef.SetReference("", localizationKey);
                }
                return true;
            }
            catch (System.Exception ex)
            {
                GameLogger.Warning(this.name, $"Failed to set localization key '{localizationKey}': {ex.Message}");
                return false;
            }
        }

        private void LoadBindingOverrides(string json)
        {
            if (!InputManager.HasInstance)
                return;

            var inputManager = InputManager.Instance;
            if (inputManager != null)
            {
                inputManager.LoadBindingOverridesFromJson(json);
                ScheduleRefreshBindItems();
            }
        }
        #endregion

        #region Publishing Methods
        private void PublishInputBindsSettingsChanged(InputBindsSettings inputBinds)
        {
            if (!EventController.HasInstance)
                return;

            EventController.Instance.Publish(new InputBindsSettingsChanged(inputBinds));
        }
        #endregion

        #region IUiUpdateGuardTarget
        public bool IsUpdatingUi => _isUpdatingUI;

        public void BeginUiUpdate()
        {
            _isUpdatingUI = true;
        }

        public void EndUiUpdate()
        {
            _isUpdatingUI = false;
        }
        #endregion

        #region ISettingCategory
        public string CategoryId => "Input";

        public void EnableCategory()
        {
            gameObject.SetActive(true);
        }

        public void DisableCategory()
        {
            gameObject.SetActive(false);
        }
        #endregion

        #region Nested Types
        private struct BindingViewModel
        {
            public InputAction Action;
            public int BindingIndex;
            public string ActionName;
            public InputBinding Binding;
        }
        #endregion
    }
}
