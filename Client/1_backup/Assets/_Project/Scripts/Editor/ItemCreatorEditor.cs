using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using DataExecute;

[CustomEditor(typeof(ItemCreator)), CanEditMultipleObjects]
public class ItemCreatorEditor : Editor
{
    ItemCreator item;
    SerializedProperty data;
    string status = "";   // 버튼 결과 표시 (버튼 안에서 LabelField를 그리면 한 프레임만 보이고 사라짐)
    private void OnEnable()
    {
        item = target as ItemCreator;
        data = serializedObject.FindProperty("data");
    }
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        Undo.RecordObject(item, "Edit Item");
        EditorGUILayout.PropertyField(data.FindPropertyRelative("id"),new GUIContent("아이디"));
        if (status != "") EditorGUILayout.HelpBox(status, MessageType.Info);
        if (GUILayout.Button("아이템 불려오기"))
        {
            var a = new UserDataManager();
           var b=  a.LoadItemData(data.FindPropertyRelative("id").stringValue);
            if (b != null)
            {
                item.data = b;
                status = "불려오기 성공";
            }
            else
                status = "불려오기 실패";
        }
        if (GUILayout.Button("초기화"))
        {
            item.data = new ItemData();

        }
        EditorGUILayout.LabelField("\n");
        EditorGUILayout.PropertyField(data.FindPropertyRelative("Name"), new GUIContent("이름"));
        EditorGUILayout.LabelField("설명");
        data.FindPropertyRelative("desc").stringValue = EditorGUILayout.TextArea(data.FindPropertyRelative("desc").stringValue);
        EditorGUILayout.LabelField("\n");
        if (GUILayout.Button("아이템 생성"))
        {
            var a = new UserDataManager();
            a.CreateItemData(item.data);
            status = "아이템 생성: " + item.data.id;
        }
        serializedObject.ApplyModifiedProperties();
    }
}
