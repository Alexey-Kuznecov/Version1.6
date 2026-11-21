
using System;
using System.Collections.Generic;
using System.Linq;
using UnityCommander.Services.Interfaces;

namespace UnityCommander.Services.Bootstrap
{
    public sealed class ExtensionStateValidator
    {
        private readonly IToolRegistry _toolRegistry;

        public ExtensionStateValidator(IToolRegistry toolRegistry)
        {
            _toolRegistry = toolRegistry;
        }

        public void Validate(
            IDictionary<string, string> states,
            IEnumerable<string> existingContentIds)
        {
            var contentIds = existingContentIds.ToHashSet(
                StringComparer.OrdinalIgnoreCase);

            foreach (var descriptor in _toolRegistry.GetAll())
            {
                if (descriptor is not IToolStateDescriptor stateDescriptor)
                    continue;

                var expectedStateIds = contentIds
                    .Where(id => id.Equals(
                        descriptor.Id,
                        StringComparison.OrdinalIgnoreCase) ||
                        id.StartsWith(
                            descriptor.Id + ":",
                            StringComparison.OrdinalIgnoreCase))
                    .Select(stateDescriptor.GetStateId)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var staleKeys = states.Keys
                    .Where(stateDescriptor.OwnsState)
                    .Where(key => !expectedStateIds.Contains(key))
                    .ToList();

                foreach (var key in staleKeys)
                    states.Remove(key);
            }
        }
    }
}
