#if UNITY_IOS
// Copyright (C) 2020 Google, LLC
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
    internal class ResponseInfoClient : IResponseInfoClient
    {
        private readonly IntPtr _iosResponseInfo;
        private readonly object _owner;

        public ResponseInfoClient(ResponseInfoClientType type, IntPtr ptr, object owner = null)
        {
            _owner = owner;
            if (type == ResponseInfoClientType.AdLoaded)
            {
                _iosResponseInfo = Externs.GADUGetResponseInfo(ptr);
            }
            else if (type == ResponseInfoClientType.AdError)
            {
                _iosResponseInfo = Externs.GADUGetAdErrorResponseInfo(ptr);
            }
            GC.KeepAlive(_owner);
        }

        public ResponseInfoClient(IntPtr iOSClient)
        {
            _iosResponseInfo = iOSClient;
        }

        public List<IAdapterResponseInfoClient> GetAdapterResponses()
        {
            var list = new List<IAdapterResponseInfoClient>();
            if (_iosResponseInfo == IntPtr.Zero)
            {
                return list;
            }

            int count = Externs.GADUResponseInfoAdNetworkCount(_iosResponseInfo);
            for (int i = 0; i < count; i++)
            {
                var adNetworkRef = Externs.GADUResponseInfoAdNetworkAtIndex(_iosResponseInfo, i);
                if (adNetworkRef == IntPtr.Zero)
                  continue;
                list.Add(new AdapterResponseInfoClient(adNetworkRef, _owner));
            }
            GC.KeepAlive(_owner);
            return list;
        }

        public IAdapterResponseInfoClient GetLoadedAdapterResponseInfo()
        {
            if (_iosResponseInfo == IntPtr.Zero)
            {
                return null;
            }

            var adapterRef = Externs.GADUResponseInfoLoadedAdNetworkResponseInfo(_iosResponseInfo);
            GC.KeepAlive(_owner);
            return adapterRef == IntPtr.Zero
                    ? null
                    : new AdapterResponseInfoClient(adapterRef, _owner);
        }

        public Dictionary<string, string> GetResponseExtras()
        {
            Dictionary<string, string> dict = new Dictionary<string, string>();
            if (_iosResponseInfo == IntPtr.Zero)
            {
                return dict;
            }

            int count = Externs.GADUResponseInfoExtrasCount(_iosResponseInfo);
            for (int i = 0; i < count; i++)
            {
                string key = Externs.GADUResponseInfoExtrasKey(_iosResponseInfo, i);
                string val = Externs.GADUResponseInfoExtrasValue(_iosResponseInfo, key);
                dict.Add(key, val);
            }
            GC.KeepAlive(_owner);
            return dict;
        }

        public string GetMediationAdapterClassName()
        {
            if (_iosResponseInfo == IntPtr.Zero)
            {
                return string.Empty;
            }

            string className = Externs.GADUResponseInfoMediationAdapterClassName(_iosResponseInfo);
            GC.KeepAlive(_owner);
            return className;
        }

        public string GetResponseId()
        {
            if (_iosResponseInfo == IntPtr.Zero)
            {
                return string.Empty;
            }

            string responseId = Externs.GADUResponseInfoResponseId(_iosResponseInfo);
            GC.KeepAlive(_owner);
            return responseId;
        }

        public override string ToString()
        {
            if (_iosResponseInfo == IntPtr.Zero)
            {
                return string.Empty;
            }

            string description = Externs.GADUGetResponseInfoDescription(_iosResponseInfo);
            GC.KeepAlive(_owner);
            return description;
        }
    }
}
#endif
