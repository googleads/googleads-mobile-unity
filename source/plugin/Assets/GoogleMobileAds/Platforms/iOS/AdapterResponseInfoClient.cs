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
using System.Threading;

using GoogleMobileAds.Common;

namespace GoogleMobileAds.iOS
{
    internal class AdapterResponseInfoClient : IAdapterResponseInfoClient
    {
        private IntPtr _adapterResponseInfoPtr;

        internal AdapterResponseInfoClient(IntPtr adapterResponseInfoPtr)
        {
            if (adapterResponseInfoPtr != IntPtr.Zero)
            {
                Externs.GADURetainObject(adapterResponseInfoPtr);
            }
            _adapterResponseInfoPtr = adapterResponseInfoPtr;
        }

        ~AdapterResponseInfoClient()
        {
            IntPtr ptr = Interlocked.Exchange(ref _adapterResponseInfoPtr, IntPtr.Zero);
            if (ptr != IntPtr.Zero)
            {
                Externs.GADUReleaseObject(ptr);
            }
        }

        public string AdapterClassName
        {
            get
            {
                if (_adapterResponseInfoPtr == IntPtr.Zero)
                {
                    return string.Empty;
                }
                string className =
                    Externs.GADUAdapterResponseInfoAdNetworkClassName(_adapterResponseInfoPtr);
                GC.KeepAlive(this);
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
                string adSourceId =
                    Externs.GADUAdapterResponseInfoAdSourceID(_adapterResponseInfoPtr);
                GC.KeepAlive(this);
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
                string adSourceName =
                    Externs.GADUAdapterResponseInfoAdSourceName(_adapterResponseInfoPtr);
                GC.KeepAlive(this);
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
                string adSourceInstanceId =
                    Externs.GADUAdapterResponseInfoAdSourceInstanceID(_adapterResponseInfoPtr);
                GC.KeepAlive(this);
                return adSourceInstanceId;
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
                string adSourceInstanceName =
                    Externs.GADUAdapterResponseInfoAdSourceInstanceName(_adapterResponseInfoPtr);
                GC.KeepAlive(this);
                return adSourceInstanceName;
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
                GC.KeepAlive(this);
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
                GC.KeepAlive(this);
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
                IAdErrorClient adErrorClient =
                    adError == IntPtr.Zero ? null : new AdErrorClient(adError);
                GC.KeepAlive(this);
                return adErrorClient;
            }
        }

        public override string ToString()
        {
            if (_adapterResponseInfoPtr == IntPtr.Zero)
            {
                return string.Empty;
            }
            string description =
                Externs.GADUAdapterResponseInfoDescription(_adapterResponseInfoPtr);
            GC.KeepAlive(this);
            return description;
        }
    }
}
#endif
