using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;

namespace FuelTransfer.SfsDesktop
{
    public sealed class SfsBindings
    {
        private readonly MethodInfo resourceAmountGetter;
        private readonly MethodInfo resourceSpaceGetter;
        private readonly MethodInfo addResourceMethod;
        private readonly MethodInfo takeResourceMethod;
        private readonly MethodInfo fixedDeltaTimeGetter;
        private readonly MemberInfo resourceTypeMember;
        private readonly MemberInfo partMember;
        private readonly FieldInfo transfersField;
        private readonly ConstructorInfo stockTransferConstructor;
        private readonly FieldInfo stagingDrawerMainField;
        private readonly FieldInfo addStageButtonAttachedField;
        private readonly FieldInfo addStageButtonFixedField;
        private readonly FieldInfo stagesGroupField;
        private readonly FieldInfo stagesWindowField;
        private readonly FieldInfo stagesHolderField;
        private readonly Dictionary<Type, MemberInfo> transferRateMembers =
            new Dictionary<Type, MemberInfo>();

        private SfsBindings(
            Type resourceModuleType,
            MethodInfo toggleTransferMethod,
            MethodInfo fuelManagerFixedUpdateMethod,
            MethodInfo resourceAmountGetter,
            MethodInfo resourceSpaceGetter,
            MethodInfo addResourceMethod,
            MethodInfo takeResourceMethod,
            MethodInfo fixedDeltaTimeGetter,
            MemberInfo resourceTypeMember,
            MemberInfo partMember,
            FieldInfo transfersField,
            ConstructorInfo stockTransferConstructor,
            MethodInfo fuelTransferDrawerLateUpdateMethod,
            MethodInfo fuelTransferDrawerPlayerChangeMethod,
            FieldInfo stagingDrawerMainField,
            FieldInfo addStageButtonAttachedField,
            FieldInfo addStageButtonFixedField,
            FieldInfo stagesGroupField,
            FieldInfo stagesWindowField,
            FieldInfo stagesHolderField)
        {
            ResourceModuleType = resourceModuleType;
            ToggleTransferMethod = toggleTransferMethod;
            FuelManagerFixedUpdateMethod = fuelManagerFixedUpdateMethod;
            this.resourceAmountGetter = resourceAmountGetter;
            this.resourceSpaceGetter = resourceSpaceGetter;
            this.addResourceMethod = addResourceMethod;
            this.takeResourceMethod = takeResourceMethod;
            this.fixedDeltaTimeGetter = fixedDeltaTimeGetter;
            this.resourceTypeMember = resourceTypeMember;
            this.partMember = partMember;
            this.transfersField = transfersField;
            this.stockTransferConstructor = stockTransferConstructor;
            this.stagingDrawerMainField = stagingDrawerMainField;
            this.addStageButtonAttachedField = addStageButtonAttachedField;
            this.addStageButtonFixedField = addStageButtonFixedField;
            this.stagesGroupField = stagesGroupField;
            this.stagesWindowField = stagesWindowField;
            this.stagesHolderField = stagesHolderField;
            FuelTransferDrawerLateUpdateMethod = fuelTransferDrawerLateUpdateMethod;
            FuelTransferDrawerPlayerChangeMethod = fuelTransferDrawerPlayerChangeMethod;
        }

        public Type ResourceModuleType { get; private set; }
        public MethodInfo ToggleTransferMethod { get; private set; }
        public MethodInfo FuelManagerFixedUpdateMethod { get; private set; }
        public MethodInfo FuelTransferDrawerLateUpdateMethod { get; private set; }
        public MethodInfo FuelTransferDrawerPlayerChangeMethod { get; private set; }

        public static bool TryCreate(out SfsBindings bindings, out string error)
        {
            bindings = null;
            error = null;

            Type moduleType = FindType("SFS.Parts.Modules.ResourceModule");
            if (moduleType == null)
            {
                error = "SFS.Parts.Modules.ResourceModule was not found.";
                return false;
            }

            MethodInfo toggle = FindInstanceMethod(moduleType, "ToggleTransfer", 0);
            MethodInfo getAmount = FindGetter(moduleType, "ResourceAmount");
            MethodInfo getSpace = FindGetter(moduleType, "ResourceSpace");
            MethodInfo add = FindNumericMethod(moduleType, "AddResource");
            MethodInfo take = FindNumericMethod(moduleType, "TakeResource");
            MemberInfo resourceType = FindMember(moduleType, "resourceType");
            MemberInfo part = FindMember(moduleType, "part");
            MethodInfo fixedUpdate = FindFuelManagerFixedUpdate(moduleType.Assembly);
            Type worldTimeType = moduleType.Assembly.GetType(
                "SFS.World.WorldTime",
                false);
            MethodInfo fixedDeltaTime = worldTimeType == null
                ? null
                : FindStaticMethod(worldTimeType, "get_FixedDeltaTime", 0);
            Type resourcesType = moduleType.Assembly.GetType(
                "SFS.World.Resources",
                false);
            FieldInfo transfers = resourcesType == null
                ? null
                : resourcesType.GetField(
                    "transfers",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Type stockTransferType = resourcesType == null
                ? null
                : resourcesType.GetNestedType(
                    "Transfer",
                    BindingFlags.Public | BindingFlags.NonPublic);
            ConstructorInfo stockTransfer = FindConstructor(stockTransferType, 2);
            Type drawerType = moduleType.Assembly.GetType(
                "_Game.Drawers.FuelTransferDrawer",
                false);
            MethodInfo drawerLateUpdate = drawerType == null
                ? null
                : FindInstanceMethod(drawerType, "LateUpdate", 0);
            MethodInfo drawerPlayerChange = drawerType == null
                ? null
                : FindInstanceMethod(drawerType, "OnPlayerChange", 0);
            Type stagingDrawerType = moduleType.Assembly.GetType(
                "SFS.World.StagingDrawer",
                false);
            FieldInfo stagingDrawerMain = stagingDrawerType == null
                ? null
                : stagingDrawerType.GetField(
                    "main",
                    BindingFlags.Static |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);
            FieldInfo addStageButtonAttached = stagingDrawerType == null
                ? null
                : stagingDrawerType.GetField(
                    "addStageButton_Attached",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);
            FieldInfo addStageButtonFixed = stagingDrawerType == null
                ? null
                : stagingDrawerType.GetField(
                    "addStageButton_Fixed",
                    BindingFlags.Instance |
                     BindingFlags.Public |
                     BindingFlags.NonPublic);
            FieldInfo stagesGroup = FindInstanceField(
                stagingDrawerType,
                "stagesGroup");
            FieldInfo stagesWindow = FindInstanceField(
                stagingDrawerType,
                "stagesWindow");
            FieldInfo stagesHolder = FindInstanceField(
                stagingDrawerType,
                "stagesHolder");

            if (toggle == null ||
                getAmount == null ||
                getSpace == null ||
                add == null ||
                take == null ||
                resourceType == null ||
                part == null ||
                fixedUpdate == null ||
                fixedDeltaTime == null ||
                transfers == null ||
                stockTransfer == null ||
                drawerLateUpdate == null ||
                drawerPlayerChange == null ||
                stagingDrawerMain == null ||
                addStageButtonAttached == null ||
                addStageButtonFixed == null ||
                stagesGroup == null ||
                stagesWindow == null ||
                stagesHolder == null)
            {
                error =
                    "Required 1.6.00.16 fuel API signatures were not found. " +
                    "The mod will not guess incompatible methods.";
                return false;
            }

            bindings = new SfsBindings(
                moduleType,
                toggle,
                fixedUpdate,
                getAmount,
                getSpace,
                add,
                take,
                fixedDeltaTime,
                resourceType,
                part,
                transfers,
                stockTransfer,
                drawerLateUpdate,
                drawerPlayerChange,
                stagingDrawerMain,
                addStageButtonAttached,
                addStageButtonFixed,
                stagesGroup,
                stagesWindow,
                stagesHolder);
            return true;
        }

        public bool IsResourceModule(object instance)
        {
            return instance != null && ResourceModuleType.IsInstanceOfType(instance);
        }

        public bool IsModuleValid(object module)
        {
            if (!IsResourceModule(module))
            {
                return false;
            }

            UnityEngine.Object unityObject = module as UnityEngine.Object;
            if (object.ReferenceEquals(unityObject, null))
            {
                return true;
            }

            return unityObject;
        }

        public string GetRuntimeId(object module)
        {
            UnityEngine.Object unityObject = module as UnityEngine.Object;
            if (unityObject != null)
            {
                return unityObject.GetInstanceID().ToString();
            }

            return RuntimeHelpers.GetHashCode(module).ToString();
        }

        public string GetResourceId(object module)
        {
            object resourceType = ReadMember(resourceTypeMember, module);
            if (resourceType == null)
            {
                return string.Empty;
            }

            return resourceType.GetType().FullName + ":" +
                   RuntimeHelpers.GetHashCode(resourceType);
        }

        public double GetAmount(object module)
        {
            return Convert.ToDouble(resourceAmountGetter.Invoke(module, null));
        }

        public double GetSpace(object module)
        {
            return Convert.ToDouble(resourceSpaceGetter.Invoke(module, null));
        }

        public double GetBaseRate(object module)
        {
            object resourceType = ReadMember(resourceTypeMember, module);
            if (resourceType == null)
            {
                throw new InvalidOperationException("Resource type is missing.");
            }

            Type type = resourceType.GetType();
            MemberInfo member;
            if (!transferRateMembers.TryGetValue(type, out member))
            {
                member = FindMember(type, "transferRate");
                if (member == null)
                {
                    throw new MissingMemberException(type.FullName, "transferRate");
                }

                transferRateMembers.Add(type, member);
            }

            return Convert.ToDouble(ReadMember(member, resourceType));
        }

        public double GetFixedDeltaTime()
        {
            return Convert.ToDouble(fixedDeltaTimeGetter.Invoke(null, null));
        }

        public object GetTransferModule(object module)
        {
            return ReadNamedMember(module, "parent", "Parent") ?? module;
        }

        public IList GetStockTransfers(object module)
        {
            object rocket = GetGroupToken(module);
            object resources = ReadNamedMember(rocket, "resources", "Resources");
            if (resources == null)
            {
                throw new MissingMemberException("The tank rocket has no resources manager.");
            }

            IList transfers = transfersField.GetValue(resources) as IList;
            if (transfers == null)
            {
                throw new InvalidOperationException(
                    "The stock fuel transfer list is unavailable.");
            }

            return transfers;
        }

        public object CreateStockTransfer(object module)
        {
            object part = ReadMember(partMember, module);
            if (part == null)
            {
                throw new InvalidOperationException("The tank part is unavailable.");
            }

            return stockTransferConstructor.Invoke(
                new object[] { part, GetTransferModule(module) });
        }

        public Component GetStockAddStageButton()
        {
            object drawer = GetStagingDrawer();
            if (drawer == null)
            {
                return null;
            }

            Component attached =
                addStageButtonAttachedField.GetValue(drawer) as Component;
            Component fixedButton =
                addStageButtonFixedField.GetValue(drawer) as Component;
            if (attached != null &&
                attached.gameObject != null &&
                attached.gameObject.activeInHierarchy)
            {
                return attached;
            }

            if (fixedButton != null &&
                fixedButton.gameObject != null &&
                fixedButton.gameObject.activeInHierarchy)
            {
                return fixedButton;
            }

            return attached ?? fixedButton;
        }

        public VerticalLayoutGroup GetStockStagesGroup()
        {
            object drawer = GetStagingDrawer();
            return drawer == null
                ? null
                : stagesGroupField.GetValue(drawer) as VerticalLayoutGroup;
        }

        public RectTransform GetStockStagesWindow()
        {
            object drawer = GetStagingDrawer();
            return drawer == null
                ? null
                : stagesWindowField.GetValue(drawer) as RectTransform;
        }

        public RectTransform GetStockStagesHolder()
        {
            object drawer = GetStagingDrawer();
            return drawer == null
                ? null
                : stagesHolderField.GetValue(drawer) as RectTransform;
        }

        private object GetStagingDrawer()
        {
            return stagingDrawerMainField.GetValue(null);
        }

        public double TakeResource(object module, double amount)
        {
            double before = GetAmount(module);
            InvokeNumeric(takeResourceMethod, module, amount);
            return Math.Max(0.0, before - GetAmount(module));
        }

        public double AddResource(object module, double amount)
        {
            double before = GetAmount(module);
            InvokeNumeric(addResourceMethod, module, amount);
            return Math.Max(0.0, GetAmount(module) - before);
        }

        public bool CanTransfer(object source, object target)
        {
            if (!IsModuleValid(source) || !IsModuleValid(target))
            {
                return false;
            }

            if (!string.Equals(
                GetResourceId(source),
                GetResourceId(target),
                StringComparison.Ordinal))
            {
                return false;
            }

            object sourceGroup = GetGroupToken(source);
            object targetGroup = GetGroupToken(target);
            return sourceGroup == null ||
                   targetGroup == null ||
                   object.ReferenceEquals(sourceGroup, targetGroup);
        }

        public object GetGroupToken(object module)
        {
            object direct = ReadNamedMember(module, "rocket", "Rocket");
            if (direct != null)
            {
                return direct;
            }

            object part = ReadNamedMember(module, "part", "Part", "parent", "Parent");
            if (part == null)
            {
                return null;
            }

            object partRocket = ReadNamedMember(part, "rocket", "Rocket");
            return partRocket ?? part;
        }

        public Component GetComponent(object module)
        {
            return module as Component;
        }

        private static Type FindType(string fullName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int index = 0; index < assemblies.Length; index++)
            {
                Type type = assemblies[index].GetType(fullName, false);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        private static FieldInfo FindInstanceField(Type type, string name)
        {
            return type == null
                ? null
                : type.GetField(
                    name,
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);
        }

        private static MethodInfo FindFuelManagerFixedUpdate(Assembly gameAssembly)
        {
            Type[] types;
            try
            {
                types = gameAssembly.GetTypes();
            }
            catch (ReflectionTypeLoadException error)
            {
                types = error.Types;
            }

            for (int typeIndex = 0; typeIndex < types.Length; typeIndex++)
            {
                Type type = types[typeIndex];
                if (type == null || FindMember(type, "transfers") == null)
                {
                    continue;
                }

                MethodInfo method = FindInstanceMethod(type, "FixedUpdate", 0);
                if (method != null)
                {
                    return method;
                }
            }

            return null;
        }

        private static MethodInfo FindGetter(Type type, string propertyName)
        {
            PropertyInfo property = type.GetProperty(
                propertyName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (property != null)
            {
                return property.GetGetMethod(true);
            }

            return FindInstanceMethod(type, "get_" + propertyName, 0);
        }

        private static MethodInfo FindNumericMethod(Type type, string name)
        {
            MethodInfo[] methods = type.GetMethods(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int index = 0; index < methods.Length; index++)
            {
                MethodInfo method = methods[index];
                ParameterInfo[] parameters = method.GetParameters();
                if (method.Name == name &&
                    parameters.Length == 1 &&
                    (parameters[0].ParameterType == typeof(double) ||
                     parameters[0].ParameterType == typeof(float)))
                {
                    return method;
                }
            }

            return null;
        }

        private static MethodInfo FindInstanceMethod(Type type, string name, int parameterCount)
        {
            MethodInfo[] methods = type.GetMethods(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int index = 0; index < methods.Length; index++)
            {
                if (methods[index].Name == name &&
                    methods[index].GetParameters().Length == parameterCount)
                {
                    return methods[index];
                }
            }

            return null;
        }

        private static MethodInfo FindStaticMethod(
            Type type,
            string name,
            int parameterCount)
        {
            MethodInfo[] methods = type.GetMethods(
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            for (int index = 0; index < methods.Length; index++)
            {
                if (methods[index].Name == name &&
                    methods[index].GetParameters().Length == parameterCount)
                {
                    return methods[index];
                }
            }

            return null;
        }

        private static ConstructorInfo FindConstructor(Type type, int parameterCount)
        {
            if (type == null)
            {
                return null;
            }

            ConstructorInfo[] constructors = type.GetConstructors(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int index = 0; index < constructors.Length; index++)
            {
                if (constructors[index].GetParameters().Length == parameterCount)
                {
                    return constructors[index];
                }
            }

            return null;
        }

        private static MemberInfo FindMember(Type type, string name)
        {
            while (type != null)
            {
                FieldInfo field = type.GetField(
                    name,
                    BindingFlags.Instance |
                    BindingFlags.Static |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);
                if (field != null)
                {
                    return field;
                }

                PropertyInfo property = type.GetProperty(
                    name,
                    BindingFlags.Instance |
                    BindingFlags.Static |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);
                if (property != null)
                {
                    return property;
                }

                type = type.BaseType;
            }

            return null;
        }

        private static object ReadNamedMember(object instance, params string[] names)
        {
            if (instance == null)
            {
                return null;
            }

            for (int index = 0; index < names.Length; index++)
            {
                MemberInfo member = FindMember(instance.GetType(), names[index]);
                if (member != null)
                {
                    object value = ReadMember(member, instance);
                    if (value != null)
                    {
                        return value;
                    }
                }
            }

            return null;
        }

        private static object ReadMember(MemberInfo member, object instance)
        {
            FieldInfo field = member as FieldInfo;
            if (field != null)
            {
                return field.GetValue(instance);
            }

            PropertyInfo property = member as PropertyInfo;
            if (property != null)
            {
                return property.GetValue(instance, null);
            }

            throw new NotSupportedException("Unsupported member: " + member);
        }

        private static void InvokeNumeric(MethodInfo method, object instance, double amount)
        {
            Type parameterType = method.GetParameters()[0].ParameterType;
            object value = parameterType == typeof(float)
                ? (object)(float)amount
                : amount;
            method.Invoke(instance, new object[] { value });
        }
    }
}
