using System;
using FuelTransfer.Core;
using UnityEngine;

namespace FuelTransfer.SfsDesktop
{
    public sealed class SfsTankPort : ITankPort
    {
        private readonly SfsBindings bindings;
        private readonly object module;
        private readonly object transferModule;
        private readonly object initialGroupToken;

        public SfsTankPort(SfsBindings bindings, object module)
        {
            if (bindings == null)
            {
                throw new ArgumentNullException("bindings");
            }

            if (!bindings.IsResourceModule(module))
            {
                throw new ArgumentException("Object is not an SFS resource module.", "module");
            }

            this.bindings = bindings;
            this.module = module;
            transferModule = bindings.GetTransferModule(module);
            initialGroupToken = bindings.GetGroupToken(module);
            RuntimeId = bindings.GetRuntimeId(transferModule);
            ResourceType = bindings.GetResourceId(transferModule);
        }

        public string RuntimeId { get; private set; }
        public string ResourceType { get; private set; }
        public double Amount { get { return bindings.GetAmount(transferModule); } }
        public double Capacity { get { return Amount + bindings.GetSpace(transferModule); } }
        public double BaseRate { get { return bindings.GetBaseRate(transferModule); } }
        public Component Component { get { return bindings.GetComponent(module); } }
        internal object Module { get { return module; } }

        public bool IsValid
        {
            get
            {
                if (!bindings.IsModuleValid(module) ||
                    !bindings.IsModuleValid(transferModule))
                {
                    return false;
                }

                object currentGroupToken = bindings.GetGroupToken(module);
                return initialGroupToken == null ||
                       currentGroupToken == null ||
                       object.ReferenceEquals(initialGroupToken, currentGroupToken);
            }
        }

        public bool CanTransferTo(ITankPort other)
        {
            SfsTankPort target = other as SfsTankPort;
            return target != null &&
                   bindings.CanTransfer(transferModule, target.transferModule) &&
                   bindings.CanTransfer(module, target.module);
        }

        public double TakeResource(double requestedAmount)
        {
            return bindings.TakeResource(transferModule, requestedAmount);
        }

        public double AddResource(double requestedAmount)
        {
            return bindings.AddResource(transferModule, requestedAmount);
        }
    }
}
