using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class RobotAnimationPreviewCycler : MonoBehaviour
{
    private Animator _animator;
    private AnimationClip[] _clips;
    private string[] _stateNames;
    private int _currentIndex;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        if (_animator == null || _animator.runtimeAnimatorController == null)
            return;

        _clips = _animator.runtimeAnimatorController.animationClips
            .Where(clip => clip != null)
            .OrderBy(clip => clip.name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var usedNames = new HashSet<string>(StringComparer.Ordinal);
        _stateNames = new string[_clips.Length];
        for (var i = 0; i < _clips.Length; i++)
        {
            var baseName = _clips[i].name.Replace('.', '_');
            var stateName = baseName;
            var duplicateIndex = 2;
            while (!usedNames.Add(stateName))
                stateName = baseName + "_" + duplicateIndex++;
            _stateNames[i] = stateName;
        }
    }

    private void Start()
    {
        if (_clips == null || _clips.Length == 0)
            return;

        var activeClips = _animator.GetCurrentAnimatorClipInfo(0);
        if (activeClips.Length == 0)
            return;

        var activeName = activeClips[0].clip.name;
        var activeIndex = Array.FindIndex(_clips, clip => clip.name == activeName);
        if (activeIndex >= 0)
            _currentIndex = activeIndex;
    }

    private void Update()
    {
        if (_clips == null || _clips.Length == 0 || Keyboard.current == null)
            return;

        if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
            PlayAt(_currentIndex + 1);
        else if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
            PlayAt(_currentIndex - 1);
    }

    private void PlayAt(int index)
    {
        _currentIndex = (index + _clips.Length) % _clips.Length;
        _animator.Play(_stateNames[_currentIndex], 0, 0f);
    }

    private void OnGUI()
    {
        if (_clips == null || _clips.Length == 0)
            return;

        var row = transform.position.x < 0f ? 0 : 1;
        var text = $"{gameObject.name}: {_clips[_currentIndex].name}   ← / →";
        GUI.Box(new Rect(12f, 12f + row * 36f, 640f, 30f), text);
    }
}
