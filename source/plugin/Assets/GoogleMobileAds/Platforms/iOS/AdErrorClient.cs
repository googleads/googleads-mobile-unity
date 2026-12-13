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
using GoogleMobileAds.Common;

namespace GoogleMobileAds.iOS
{
    internal class AdErrorClient : IAdErrorClient
    {
        private readonly IntPtr _error;
        private readonly object _owner;

        public AdErrorClient(IntPtr error, object owner = null)
        {
            _error = error;
            _owner = owner;
        }

        public int GetCode()
        {
            int code = Externs.GADUGetAdErrorCode(_error);
            GC.KeepAlive(_owner);
            return code;
        }

        public string GetDomain()
        {
            string domain = Externs.GADUGetAdErrorDomain(_error);
            GC.KeepAlive(_owner);
            return domain;
        }

        public string GetMessage()
        {
            string message = Externs.GADUGetAdErrorMessage(_error);
            GC.KeepAlive(_owner);
            return message;
        }

        public IAdErrorClient GetCause()
        {
            IntPtr causePtr = Externs.GADUGetAdErrorUnderLyingError(_error);
            GC.KeepAlive(_owner);
            return new AdErrorClient(causePtr, _owner);
        }

        public override string ToString()
        {
            string description = Externs.GADUGetAdErrorDescription(_error);
            GC.KeepAlive(_owner);
            return description;
        }
    }
}
#endif
