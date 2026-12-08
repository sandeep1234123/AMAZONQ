import React from 'react';
import { BellIcon, UserCircleIcon } from '@heroicons/react/24/outline';

const Header: React.FC = () => {
  return (
    <header className="bg-white shadow-sm border-b border-gray-200">
      <div className="flex items-center justify-between px-6 py-4">
        {/* Page title will be dynamic based on route */}
        <div>
          <h2 className="text-2xl font-semibold text-gray-900">
            Dashboard
          </h2>
          <p className="text-sm text-gray-600">
            Manage your products efficiently
          </p>
        </div>

        {/* Right side actions */}
        <div className="flex items-center space-x-4">
          {/* Notifications */}
          <button className="p-2 text-gray-400 hover:text-gray-600 transition-colors duration-200">
            <BellIcon className="w-6 h-6" />
          </button>

          {/* User menu */}
          <div className="flex items-center space-x-3">
            <div className="text-right">
              <p className="text-sm font-medium text-gray-900">Admin User</p>
              <p className="text-xs text-gray-500">admin@example.com</p>
            </div>
            <button className="p-1 text-gray-400 hover:text-gray-600 transition-colors duration-200">
              <UserCircleIcon className="w-8 h-8" />
            </button>
          </div>
        </div>
      </div>
    </header>
  );
};

export default Header;