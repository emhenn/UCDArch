using System;
using System.Collections.Concurrent;
using NHibernate;
using NHibernate.Metadata;
using NHibernate.Type;

namespace UCDArch.Data.NHibernate
{
    public sealed class TimestampTransientInterceptor : EmptyInterceptor
    {
        private readonly ISessionFactory _sf;

        // Per-type cache to avoid repeated metadata checks.
        private readonly ConcurrentDictionary<Type, TypeInfo> _cache =
            new ConcurrentDictionary<Type, TypeInfo>();

        private sealed class TypeInfo
        {
            public IClassMetadata Meta { get; set; }
            public bool IsEligible { get; set; }           // composite id + versioned + have version prop name
            public string VersionPropertyName { get; set; } // used for fast GetPropertyValue
        }

        public TimestampTransientInterceptor(ISessionFactory sessionFactory)
        {
            if (sessionFactory == null) throw new ArgumentNullException(nameof(sessionFactory));
            _sf = sessionFactory;
        }

        public override bool? IsTransient(object entity)
        {
            if (entity == null) return null;

            var t = entity.GetType();
            var info = _cache.GetOrAdd(t, BuildTypeInfo);

            if (!info.IsEligible) return null;

            // Read the current version value; null => treat as transient.
            var versionValue = info.Meta.GetPropertyValue(entity, info.VersionPropertyName);
            return versionValue == null ? (bool?)true : (bool?)false;
        }

        private TypeInfo BuildTypeInfo(Type t)
        {
            var meta = _sf.GetClassMetadata(t);
            if (meta == null)
            {
                return new TypeInfo
                {
                    Meta = null,
                    IsEligible = false,
                    VersionPropertyName = null
                };
            }

            var isCompositeId = meta.IdentifierType is ComponentType;
            var isVersioned = meta.IsVersioned;

            // NH 3.x exposes VersionProperty (index into PropertyNames)
            string versionPropName = null;
            if (isVersioned)
            {
                int idx = meta.VersionProperty; // -1 if none
                if (idx >= 0)
                {
                    var names = meta.PropertyNames;
                    if (idx < names.Length) versionPropName = names[idx];
                }
            }

            return new TypeInfo
            {
                Meta = meta,
                IsEligible = isCompositeId && isVersioned && !string.IsNullOrEmpty(versionPropName),
                VersionPropertyName = versionPropName
            };
        }
    }
}