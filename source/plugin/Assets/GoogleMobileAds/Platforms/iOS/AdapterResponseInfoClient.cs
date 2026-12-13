#if UNITY_IOS
// Copyright (C) 2022 Google, LLC
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//      http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System;
using System.Collections.Generic;

using GoogleMobileAds.Common;

namespace GoogleMobileAds.iOS
{
    internal class AdapterResponseInfoClient : IAdapterResponseInfoClient
    {
        private readonly IntPtr _adapterResponseInfoPtr;
        private readonly object _owner;

        internal AdapterResponseInfoClient(IntPtr adapterResponseInfoPtr, object owner = null)
        {
            _adapterResponseInfoPtr = adapterResponseInfoPtr;
            _owner = owner;
        }

        public string AdapterClassName
        {
            get
            {
                if (_adapterResponseInfoPtr == IntPtr.Zero)
                {
                    return string.Empty;
                }
                string className = Externs.GADUAdapterResponseInfoAdNetworkClassName(
                    _adapterResponseInfoPtr);
                GC.KeepAlive(_owner);
                return className;
            }
        }

        public string AdSourceId
        {
            get
            {
                if (_adapterResponseInfoPtr == IntPtr.Zero)
                {
                    return string.Empty;
                }
                string adSourceId = Externs.GADUAdapterResponseInfoAdSourceID(
                    _adapterResponseInfoPtr);
                GC.KeepAlive(_owner);
                return adSourceId;
            }
        }

        public string AdSourceName
        {
            get
            {
                if (_adapterResponseInfoPtr == IntPtr.Zero)
                {
                    return string.Empty;
                }
                string adSourceName = Externs.GADUAdapterResponseInfoAdSourceName(
                    _adapterResponseInfoPtr);
                GC.KeepAlive(_owner);
                return adSourceName;
            }
        }

        public string AdSourceInstanceId
        {
            get
            {
                if (_adapterResponseInfoPtr == IntPtr.Zero)
                {
                    return string.Empty;
                }
                string instanceId = Externs.GADUAdapterResponseInfoAdSourceInstanceID(
                    _adapterResponseInfoPtr);
                GC.KeepAlive(_owner);
                return instanceId;
            }
        }

        public string AdSourceInstanceName
        {
            get
            {
                if (_adapterResponseInfoPtr == IntPtr.Zero)
                {
                    return string.Empty;
                }
                string instanceName = Externs.GADUAdapterResponseInfoAdSourceInstanceName(
                    _adapterResponseInfoPtr);
                GC.KeepAlive(_owner);
                return instanceName;
            }
        }

        public long LatencyMillis
        {
            get
            {
                if (_adapterResponseInfoPtr == IntPtr.Zero)
                {
                    return 0;
                }
                long latency = Externs.GADUAdapterResponseInfoLatency(_adapterResponseInfoPtr);
                GC.KeepAlive(_owner);
                return latency;
            }
        }

        public Dictionary<string, string> AdUnitMapping
        {
            get
            {
                if (_adapterResponseInfoPtr == IntPtr.Zero)
                {
                    return new Dictionary<string, string>();
                }
                int count = Externs.GADUAdapterResponseInfoAdUnitMappingCount(
                        _adapterResponseInfoPtr);

                Dictionary<string, string> dict = new Dictionary<string, string>();
                for (int i = 0; i < count; i++)
                {
                    string key = Externs.GADUAdapterResponseInfoAdUnitMappingKey(
                            _adapterResponseInfoPtr, i);
                    string val = Externs.GADUAdapterResponseInfoAdUnitMappingValue(
                            _adapterResponseInfoPtr, key);
                    dict.Add(key, val);
                }
                GC.KeepAlive(_owner);
                return dict;
            }
        }

        public IAdErrorClient AdError
        {
            get
            {
                if (_adapterResponseInfoPtr == IntPtr.Zero)
                {
                    return null;
                }
                IntPtr adError = Externs.GADUAdapterResponseInfoAdError(_adapterResponseInfoPtr);
                GC.KeepAlive(_owner);
                return adError == IntPtr.Zero ? null : new AdErrorClient(adError, _owner);
            }
        }

        public override string ToString()
        {
            if (_adapterResponseInfoPtr == IntPtr.Zero)
            {
                return string.Empty;
            }
            string description = Externs.GADUAdapterResponseInfoDescription(
                _adapterResponseInfoPtr);
            GC.KeepAlive(_owner);
            return description;
        }
    }
}
#endif
