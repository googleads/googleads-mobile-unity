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
using System.Threading;
using GoogleMobileAds.Common;

namespace GoogleMobileAds.iOS
{
    internal class LoadAdErrorClient : ILoadAdErrorClient
    {
        private IntPtr error;

        public LoadAdErrorClient(IntPtr error)
        {
            if (error != IntPtr.Zero)
            {
                Externs.GADURetainObject(error);
            }
            this.error = error;
        }

        ~LoadAdErrorClient()
        {
            IntPtr ptr = Interlocked.Exchange(ref this.error, IntPtr.Zero);
            if (ptr != IntPtr.Zero)
            {
                Externs.GADUReleaseObject(ptr);
            }
        }

        public int GetCode()
        {
            if (error == IntPtr.Zero)
            {
                return 0;
            }
            int code = Externs.GADUGetAdErrorCode(error);
            GC.KeepAlive(this);
            return code;
        }

        public string GetDomain()
        {
            if (error == IntPtr.Zero)
            {
                return string.Empty;
            }
            string domain = Externs.GADUGetAdErrorDomain(error);
            GC.KeepAlive(this);
            return domain;
        }

        public string GetMessage()
        {
            if (error == IntPtr.Zero)
            {
                return string.Empty;
            }
            string message = Externs.GADUGetAdErrorMessage(error);
            GC.KeepAlive(this);
            return message;
        }

        public IAdErrorClient GetCause()
        {
            if (error == IntPtr.Zero)
            {
                return null;
            }
            IntPtr underlyingError = Externs.GADUGetAdErrorUnderLyingError(error);
            IAdErrorClient cause =
                underlyingError == IntPtr.Zero ? null : new AdErrorClient(underlyingError);
            GC.KeepAlive(this);
            return cause;
        }

        public IResponseInfoClient GetResponseInfoClient()
        {
            IResponseInfoClient responseInfoClient =
                new ResponseInfoClient(ResponseInfoClientType.AdError, error);
            GC.KeepAlive(this);
            return responseInfoClient;
        }

        public override string ToString()
        {
            if (error == IntPtr.Zero)
            {
                return string.Empty;
            }
            string description = Externs.GADUGetAdErrorDescription(error);
            GC.KeepAlive(this);
            return description;
        }
    }
}
#endif
